using System.IO;
using System.Text;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>
    /// TextWriter that turns the lines written to it into ScriptLog entries. The parser reports through
    /// the console with the prefixes "(I) ", "(W) " and "(E) "; the prefix selects the level, lines
    /// without a prefix are info.
    /// </summary>
    sealed class ConsoleCapture : TextWriter
    {
        readonly ScriptLog m_log;
        readonly StringBuilder m_line = new StringBuilder();

        public ConsoleCapture(ScriptLog log)
        {
            m_log = log;
        }

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value)
        {
            if (value == '\n')
                EmitLine();
            else if (value != '\r')
                m_line.Append(value);
        }

        public override void Write(string value)
        {
            if (value == null)
                return;
            foreach (char c in value)
                Write(c);
        }

        public override void WriteLine(string value)
        {
            Write(value);
            Write('\n');
        }

        /// <summary>Emits a pending partial line.</summary>
        public override void Flush()
        {
            if (m_line.Length > 0)
                EmitLine();
        }

        void EmitLine()
        {
            string text = m_line.ToString().Trim();
            m_line.Length = 0;
            if (text.Length == 0)
                return;

            if (text.StartsWith("(W)"))
                m_log.Add(ScriptMessageLevel.Warning, text.Substring(3).Trim());
            else if (text.StartsWith("(E)"))
                m_log.Add(ScriptMessageLevel.Error, text.Substring(3).Trim());
            else if (text.StartsWith("(I)"))
                m_log.Add(ScriptMessageLevel.Info, text.Substring(3).Trim());
            else
                m_log.Add(ScriptMessageLevel.Info, text);
        }
    }
}
