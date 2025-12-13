#if TOOLS
#nullable enable

using System;
using System.Text.RegularExpressions;
using Godot;
using GDArray = Godot.Collections.Array;

namespace R3;

public partial class ObservableTrackerRuntimeHook : Node
{
    public override void _Ready()
    {
        ObservableTracker.EnableTracking = true;
        ObservableTracker.EnableStackTrace = true;

        EngineDebugger.RegisterMessageCapture(ObservableTrackerDebuggerPlugin.MessageHeader,
            Callable.From((string message, GDArray data) =>
            {
                var command = message.Contains(':') ? message.Substring(message.IndexOf(':') + 1) : message;

                if (command == ObservableTrackerDebuggerPlugin.Message_RequestActiveTasks)
                {
                    if (ObservableTracker.CheckAndResetDirty() || (data.Count > 0 && data[0].AsBool()))
                    {
                        GDArray states = new();

                        ObservableTracker.ForEachActiveTask(state =>
                        {
                            var displayType = state.FormattedType;

                            if (TryFindCustomName(state.StackTrace, out var customName))
                                displayType = $"[{customName}] {displayType}";

                            states.Add(new GDArray
                            {
                                state.TrackingId, displayType, state.AddTime.Ticks, state.StackTrace
                            });
                        });

                        EngineDebugger.SendMessage(
                            ObservableTrackerDebuggerPlugin.MessageHeader + ":" +
                            ObservableTrackerDebuggerPlugin.Message_ReceiveActiveTasks,
                            new GDArray { true, states });
                    }
                    else
                    {
                        EngineDebugger.SendMessage(
                            ObservableTrackerDebuggerPlugin.MessageHeader + ":" +
                            ObservableTrackerDebuggerPlugin.Message_ReceiveActiveTasks, new GDArray { false });
                    }

                    return true;
                }

                if (command == ObservableTrackerDebuggerPlugin.Message_SetEnableStates && data.Count >= 2)
                {
                    ObservableTracker.EnableTracking = data[0].AsBool();
                    ObservableTracker.EnableStackTrace = data[1].AsBool();
                    return true;
                }

                if (command == ObservableTrackerDebuggerPlugin.Message_InvokeGCCollect)
                {
                    GC.Collect(0);
                    return true;
                }

                return true;
            }));
    }

    private bool TryFindCustomName(string rawStack, out string? name)
    {
        name = null;
        if (string.IsNullOrEmpty(rawStack))
            return false;

        var lines = rawStack.Split('\n');
        for (var i = 0; i < lines.Length; i++)
            if (lines[i].Contains("ObservableSubscribeExtensions.Subscribe") && i + 1 < lines.Length)
            {
                var callPath = lines[i + 1];
                var pattern = @"in\s+(?:.*[\\/])?([^\\/]+)[\\/]([^\\/]+):line\s+(\d+)";
                var match = Regex.Match(callPath, pattern);

                if (match.Success)
                {
                    var key = $"{match.Groups[1].Value}/{match.Groups[2].Value}:{match.Groups[3].Value}";
                    name = R3Tracker.GetTag(key);
                    return name != null;
                }

                return false;
            }

        return false;
    }

    public override void _ExitTree()
    {
        EngineDebugger.UnregisterMessageCapture(ObservableTrackerDebuggerPlugin.MessageHeader);
    }
}
#endif