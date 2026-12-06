#nullable enable

using UnityEngine;
using System.Collections.Generic;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif

public class MacDialogManagerTest : MonoBehaviour
{
    // Called when the script instance is being loaded
    private void Awake()
    {
        Debug.Log("[MacDialogManagerTest] Awake called.");
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        Debug.Log("[MacDialogManagerTest] Start called.");
    }

    // Update is called once per frame
    private void Update()
    { }

    // Called when the MonoBehaviour will be destroyed
    private void OnDestroy()
    {
        Debug.Log("[MacDialogManagerTest] OnDestroy called.");
    }

    // Called when the button is clicked
    public void OnButtonClicked()
    {
        Debug.Log("[MacDialogManagerTest] OnButtonClicked called.");
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        string title = "Hello from Unity";
        string message = "This is a native macOS dialog!";
        MacDialogButton[] buttons = {
            new MacDialogButton(title: "OK", isDefault: true),
            new MacDialogButton(title: "Cancel", keyEquivalent: "\u001b"),
            new MacDialogButton(title: "Delete", keyEquivalent: "d")
        };
        MacDialogOptions options = new MacDialogOptions(
            alertStyle: MacDialogOptions.AlertStyle.Informational,
            showsHelp: true,
            showsSuppressionButton: true,
            suppressionButtonTitle: "Don't show this again",
            icon: new MacIconConfiguration(
                type: MacIconConfiguration.IconType.SystemSymbol,
                value: "info.square.fill",
                mode: MacIconConfiguration.RenderingMode.Palette,
                colors: new List<string> { "white", "systemblue", "systemblue" },
                size: 64f,
                weight: MacIconConfiguration.Weight.Regular,
                scale: MacIconConfiguration.Scale.Medium
            )
        );
        MacDialogManager.Instance.ShowDialog(title, message, buttons, options);
#endif
    }
}
