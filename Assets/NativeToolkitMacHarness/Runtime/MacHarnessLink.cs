#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// The player's end of the line protocol (VM test harness design v3, HM-1): listens on 127.0.0.1, says HELLO
    /// to the helper that connects, sends requests and files the answers. Read once a frame, like the iOS driver;
    /// while a modal system screen holds the main thread, answers wait in the socket.
    /// </summary>
    /// <remarks>
    /// One helper connection at a time. When it drops, the next one (the helper connects again every second)
    /// gets HELLO with the same run and generation, and every unanswered request is sent again with its number;
    /// the helper answers a (generation, number) it already handled from memory, without pressing again.
    /// </remarks>
    internal sealed class MacHarnessLink : IDisposable
    {
        private const float HandshakeSeconds = 10f;
        private const string LogTag = "[NTK-MAC-HARNESS]";

        private readonly string _run;
        private readonly int _generation;
        private readonly string _hello;
        private readonly SortedDictionary<int, string> _pending = new();
        private readonly Dictionary<int, string> _answers = new();
        private readonly StringBuilder _received = new();

        private TcpListener? _listener;
        private TcpClient? _client;
        private NetworkStream? _stream;
        private bool _ready;
        private float _handshakeDeadline;
        private bool _byeOk;
        private int _next;

        internal MacHarnessLink(string run, int generation, string hello)
        {
            _run = run;
            _generation = generation;
            _hello = hello;
        }

        /// <summary>Whether a helper said READY on the current connection.</summary>
        internal bool Ready => _ready;

        /// <summary>How many times a helper connected after a connection that had said READY was lost.</summary>
        internal int ReconnectCount { get; private set; }

        private bool _everReady;

        /// <summary>
        /// Starts listening. False when the port cannot be bound. SO_REUSEADDR, so a cold-started generation binds
        /// the port its predecessor used (HM-1).
        /// </summary>
        internal bool Listen(int port)
        {
            try
            {
                var listener = new TcpListener(IPAddress.Loopback, port);
                listener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                listener.Start(4);
                _listener = listener;
                return true;
            }
            catch (SocketException e)
            {
                Debug.LogWarning($"{LogTag} bind failed: {e.SocketErrorCode}");
                return false;
            }
        }

        /// <summary>Waits until a helper said READY, at most <paramref name="seconds"/>.</summary>
        internal IEnumerator WaitForHelper(float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!_ready && Time.realtimeSinceStartup < deadline)
            {
                Poll();
                yield return null;
            }
        }

        /// <summary>Sends a request and returns its number; the answer comes with <see cref="Wait"/>.</summary>
        internal int Send(string command, params string[] args)
        {
            int number = ++_next;
            string line = MacHarnessProtocol.Request(_generation, number, command, args);
            _pending[number] = line;
            if (_ready && !TryWrite(line)) Drop();
            Debug.Log($"{LogTag} sent {_generation}:{number} {command}");
            return number;
        }

        /// <summary>
        /// Waits for the answer of request <paramref name="number"/>, at most <paramref name="seconds"/>, and hands
        /// it (or null when none came) to <paramref name="done"/>. Connections made again meanwhile get the request again.
        /// </summary>
        internal IEnumerator Wait(int number, float seconds, Action<string?> done)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!_answers.ContainsKey(number) && Time.realtimeSinceStartup < deadline)
            {
                Poll();
                if (_answers.ContainsKey(number)) break;
                yield return null;
            }
            _pending.Remove(number);
            if (_answers.TryGetValue(number, out string? answer))
            {
                _answers.Remove(number);
                done(answer);
            }
            else
            {
                done(null);
            }
        }

        /// <summary>Says BYE and waits up to 10 s for "BYE ok". True when it came.</summary>
        internal IEnumerator Bye(Action<bool> done)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            bool sent = false;
            while (!_byeOk && Time.realtimeSinceStartup < deadline)
            {
                Poll();
                if (_ready && !sent)
                {
                    sent = TryWrite(MacHarnessProtocol.Bye(_run));
                    if (!sent) Drop();
                }
                yield return null;
            }
            done(_byeOk);
        }

        /// <summary>Accepts a waiting helper, finishes a handshake, files the answers that arrived.</summary>
        internal void Poll()
        {
            if (_client == null)
            {
                Accept();
                return;
            }
            if (!ReadAvailable())
            {
                Drop();
                return;
            }
            while (TakeLine(out string? line))
            {
                if (!_ready)
                {
                    if (MacHarnessProtocol.IsReady(line!, _run, _generation))
                    {
                        _ready = true;
                        if (_everReady) ReconnectCount++;
                        _everReady = true;
                        Debug.Log($"{LogTag} helper ready gen={_generation} reconnects={ReconnectCount}");
                        foreach (var pending in _pending)
                        {
                            if (_answers.ContainsKey(pending.Key)) continue;
                            if (!TryWrite(pending.Value))
                            {
                                Drop();
                                return;
                            }
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"{LogTag} the helper did not say READY for this run and generation");
                        Drop();
                        return;
                    }
                    continue;
                }
                if (line == MacHarnessProtocol.ByeOk)
                {
                    _byeOk = true;
                    continue;
                }
                if (MacHarnessProtocol.TryParseAnswer(line!, out int gen, out int number, out string answer) && gen == _generation)
                    _answers[number] = answer;
                else
                    Debug.LogWarning($"{LogTag} ignored a line that is not an answer of this generation");
            }
            if (!_ready && Time.realtimeSinceStartup > _handshakeDeadline) Drop();
        }

        public void Dispose()
        {
            Drop();
            try { _listener?.Stop(); } catch (Exception) { }
            _listener = null;
        }

        private void Accept()
        {
            if (_listener == null) return;
            try
            {
                if (!_listener.Pending()) return;
                _client = _listener.AcceptTcpClient();
                _stream = _client.GetStream();
                // A write that cannot go out does not hold the main thread for ever (iOS review v1, Codex C-8).
                _stream.WriteTimeout = 5000;
                _received.Clear();
                _ready = false;
                _handshakeDeadline = Time.realtimeSinceStartup + HandshakeSeconds;
                if (!TryWrite(_hello)) Drop();
            }
            catch (Exception e) when (e is SocketException || e is IOException || e is ObjectDisposedException || e is InvalidOperationException)
            {
                Drop();
            }
        }

        private bool ReadAvailable()
        {
            if (_client == null || _stream == null) return false;
            try
            {
                Socket socket = _client.Client;
                // A readable socket with nothing to read is a closed one.
                if (socket.Poll(0, SelectMode.SelectRead) && socket.Available == 0) return false;
                var buffer = new byte[4096];
                while (socket.Available > 0)
                {
                    int n = _stream.Read(buffer, 0, buffer.Length);
                    if (n <= 0) return false;
                    _received.Append(Encoding.UTF8.GetString(buffer, 0, n));
                    if (_received.Length > MacHarnessProtocol.MaxLineBytes * 4) return false;
                }
                return true;
            }
            catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException)
            {
                return false;
            }
        }

        private bool TakeLine(out string? line)
        {
            string text = _received.ToString();
            int end = text.IndexOf('\n');
            if (end < 0)
            {
                line = null;
                return false;
            }
            line = text.Substring(0, end).TrimEnd('\r');
            _received.Remove(0, end + 1);
            return true;
        }

        private bool TryWrite(string line)
        {
            if (_stream == null) return false;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
                _stream.Write(bytes, 0, bytes.Length);
                _stream.Flush();
                return true;
            }
            catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException)
            {
                return false;
            }
        }

        private void Drop()
        {
            if (_client != null) Debug.Log($"{LogTag} helper connection closed gen={_generation}");
            try { _stream?.Dispose(); } catch (Exception) { }
            try { _client?.Close(); } catch (Exception) { }
            _stream = null;
            _client = null;
            _ready = false;
            _received.Clear();
        }
    }
}
