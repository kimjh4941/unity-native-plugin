#nullable enable

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using JonghyunKim.NativeToolkit.Runtime.macOS.Notification;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// <see cref="MacNotificationPendingQueue"/>: the macOS Notification results owed to callers until the C ABI
    /// move (artifact/topics/macos-c-abi-2, 3-S design v3, 1.6, Codex C-1).
    /// </summary>
    public sealed class MacNotificationPendingQueueTests
    {
        [Test]
        public void RunPending_RunsInOrder()
        {
            var queue = new MacNotificationPendingQueue();
            var ran = new List<int>();
            queue.Enqueue(() => ran.Add(1));
            queue.Enqueue(() => ran.Add(2));

            Assert.That(queue.RunPending(), Is.EqualTo(2));
            Assert.That(ran, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(queue.Count, Is.Zero);
        }

        // A callback that calls the same API again: its result waits for the next frame.
        [Test]
        public void RunPending_WhatADeliveryQueuesWaitsForTheNextRun()
        {
            var queue = new MacNotificationPendingQueue();
            int runs = 0;
            void Again() { runs++; queue.Enqueue(Again); }
            queue.Enqueue(Again);

            Assert.That(queue.RunPending(), Is.EqualTo(1));
            Assert.That(runs, Is.EqualTo(1));
            Assert.That(queue.Count, Is.EqualTo(1));
            Assert.That(queue.RunPending(), Is.EqualTo(1));
            Assert.That(runs, Is.EqualTo(2));
        }

        // The manager destroyed inside a callback clears the queue: the run stops there without an exception
        // (implementation review v1, Codex C-2).
        [Test]
        public void RunPending_AClearInsideADeliveryStopsTheRun()
        {
            var queue = new MacNotificationPendingQueue();
            var ran = new List<int>();
            queue.Enqueue(() => { ran.Add(1); queue.Clear(); });
            queue.Enqueue(() => ran.Add(2));

            Assert.DoesNotThrow(() => queue.RunPending());
            Assert.AreEqual(new[] { 1 }, ran.ToArray());
            Assert.AreEqual(0, queue.Count);
            queue.Enqueue(() => ran.Add(3));
            queue.RunPending();
            Assert.AreEqual(new[] { 1, 3 }, ran.ToArray());
        }

        [Test]
        public void RunPending_OneThrows_TheRestStillRun()
        {
            var queue = new MacNotificationPendingQueue();
            bool second = false;
            queue.Enqueue(() => throw new InvalidOperationException("boom"));
            queue.Enqueue(() => second = true);
            LogAssert.Expect(LogType.Error, new Regex("boom"));

            queue.RunPending();

            Assert.That(second, Is.True);
        }
    }
}
