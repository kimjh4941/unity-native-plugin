#nullable enable
// A user's script for 1.15.0: the old Dialog/Notification namespaces are gone, so only the new ones are used.
using JonghyunKim.NativeToolkit.Runtime.Common;
#if UNITY_STANDALONE_OSX
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
using JonghyunKim.NativeToolkit.Runtime.macOS.Notification;
#endif
using UnityEngine;

public class UserScript : MonoBehaviour
{
    private void Start()
    {
#if UNITY_STANDALONE_OSX
        var button = new MacDialogButton("OK", isDefault: true);
        var options = new MacDialogOptions(MacDialogOptions.AlertStyle.Informational, icon: new MacIconConfiguration(MacIconConfiguration.IconType.AppIcon));
        string json = MacNotificationJsonBuilder.BuildContentJson(new MacNotificationContentPayload { id = "mu14", title = "MU-14" });
        Debug.Log($"[MU14] started: {button.title} {options.alertStyle} {json.Length}");
#endif
    }
}
