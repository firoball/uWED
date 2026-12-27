using System;
using System.Collections.Generic;
using System.IO;
using WDL2CS;

namespace uWED.Acknex.Runtime.Script
{
    /// <summary>Outcome of AcknexScriptLoader.Load.</summary>
    public sealed class ScriptLoadResult
    {
        public ScriptLoadResult(ScriptData data, ScriptLog log)
        {
            Data = data;
            Log = log;
        }

        /// <summary>The parsed script, null if parsing failed.</summary>
        public ScriptData Data { get; }

        public ScriptLog Log { get; }

        public bool Success => Data != null;
    }

    /// <summary>
    /// Parses a WDL script with WDL2CS. The parser reports through the console and keeps static state;
    /// both are handled here: the console is redirected into the returned log for the duration of the
    /// parse, and the parser state is reset before and after.
    /// </summary>
    public static class AcknexScriptLoader
    {
        /// <summary>Parses the script at path, including the scripts it includes.</summary>
        public static ScriptLoadResult Load(string path)
        {
            var log = new ScriptLog("WDL script");
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                log.Error($"script file not found: '{path}'");
                return new ScriptLoadResult(null, log);
            }

            log.EchoInfo = false;
            ScriptData data = null;
            TextWriter previousOut = Console.Out;
            var capture = new ConsoleCapture(log);
            try
            {
                Console.SetOut(capture);
                ParserState.Reset();

                var transformer = new ListTransformer();
                var parser = new WDLParser { Transformers = new List<Transformer> { transformer } };
                int result = parser.Parse(path);
                capture.Flush();

                if (result != 0)
                    log.Error($"'{Path.GetFileName(path)}' could not be parsed.");
                else
                    data = new ScriptData(path, transformer.List);
            }
            catch (Exception e)
            {
                capture.Flush();
                log.Error($"'{Path.GetFileName(path)}' could not be parsed: {e.Message}");
            }
            finally
            {
                Console.SetOut(previousOut);
                ParserState.Reset();
            }

            log.EchoInfo = true;
            return new ScriptLoadResult(data, log);
        }
    }
}
