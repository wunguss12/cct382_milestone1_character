using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Debug helper for builds - shows the most recent Console messages on
/// screen, so you can read warnings and errors in the .exe without the
/// Unity Editor. Press F1 to hide or show it. Remove it before you submit
/// if you do not want it visible.
/// </summary>
public class OnScreenLog : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxLines = 14;
    [SerializeField] private bool startVisible = true;

    private readonly Queue<string> lines = new Queue<string>();
    private string text = "";
    private bool visible;

    private void Awake()
    {
        visible = startVisible;
    }

    private void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    private void HandleLog(string message, string stackTrace, LogType type)
    {
        string line = type == LogType.Log ? message : $"[{type}] {message}";

        if ((type == LogType.Exception || type == LogType.Error) && !string.IsNullOrEmpty(stackTrace))
        {
            int newline = stackTrace.IndexOf('\n');
            line += " @ " + (newline > 0 ? stackTrace.Substring(0, newline) : stackTrace);
        }

        lines.Enqueue(line);

        while (lines.Count > maxLines)
            lines.Dequeue();

        text = string.Join("\n", lines);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            visible = !visible;
    }

    private void OnGUI()
    {
        if (!visible)
            return;

        Rect area = new Rect(10f, 10f, Screen.width - 20f, Screen.height * 0.45f);
        GUI.Box(area, GUIContent.none);
        GUI.Label(new Rect(area.x + 6f, area.y + 4f, area.width - 12f, area.height - 8f), text);
    }
}
