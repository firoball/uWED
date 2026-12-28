using System.Collections.Generic;
using UnityEngine;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>Severity of a ScriptMessage.</summary>
    public enum ScriptMessageLevel
    {
        Info,
        Warning,
        Error,
    }

    /// <summary>One message produced while parsing or importing a script.</summary>
    public readonly struct ScriptMessage
    {
        public ScriptMessage(ScriptMessageLevel level, string text)
        {
            Level = level;
            Text = text;
        }

        public ScriptMessageLevel Level { get; }
        public string Text { get; }
    }

    /// <summary>Collects ScriptMessages and forwards them to the Unity log.</summary>
    public sealed class ScriptLog
    {
        readonly List<ScriptMessage> m_messages = new List<ScriptMessage>();
        readonly string m_prefix;

        /// <summary>Creates a log whose Unity log entries start with prefix.</summary>
        public ScriptLog(string prefix)
        {
            m_prefix = prefix;
        }

        public IReadOnlyList<ScriptMessage> Messages => m_messages;

        /// <summary>False keeps info messages out of the Unity log (they are still collected).</summary>
        public bool EchoInfo { get; set; } = true;

        /// <summary>Writes the info messages collected so far to the Unity log as one entry, for use while
        /// EchoInfo is false. Does nothing if there are none.</summary>
        public void EchoCollectedInfo()
        {
            var text = new System.Text.StringBuilder();
            foreach (var message in m_messages)
            {
                if (message.Level == ScriptMessageLevel.Info)
                    text.Append("\n  ").Append(message.Text);
            }
            if (text.Length > 0)
                Debug.Log($"{m_prefix}: parser info{text}");
        }

        public int WarningCount { get; private set; }
        public int ErrorCount { get; private set; }

        public void Info(string text) => Add(ScriptMessageLevel.Info, text);
        public void Warning(string text) => Add(ScriptMessageLevel.Warning, text);
        public void Error(string text) => Add(ScriptMessageLevel.Error, text);

        public void Add(ScriptMessageLevel level, string text)
        {
            m_messages.Add(new ScriptMessage(level, text));
            string line = $"{m_prefix}: {text}";
            switch (level)
            {
                case ScriptMessageLevel.Warning:
                    WarningCount++;
                    Debug.LogWarning(line);
                    break;
                case ScriptMessageLevel.Error:
                    ErrorCount++;
                    Debug.LogError(line);
                    break;
                default:
                    if (EchoInfo)
                        Debug.Log(line);
                    break;
            }
        }
    }
}
