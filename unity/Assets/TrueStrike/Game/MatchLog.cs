using System;
using System.IO;
using TrueStrike.Core;
using UnityEngine;

namespace TrueStrike.Game
{
    /// <summary>
    /// Writes every match event to a CSV file for playtest analysis, and later as replay
    /// data for the AI trainer. Files go to the folder shown in the F1 help panel.
    /// </summary>
    public sealed class MatchLog : MonoBehaviour
    {
        public MatchRunner Runner;

        StreamWriter _writer;

        public string Folder { get { return Path.Combine(Application.persistentDataPath, "MatchLogs"); } }
        public string CurrentFile { get; private set; }

        void Start()
        {
            Runner.EventRaised += Write;
            Runner.MatchRestarted += Open;
            Open();
        }

        void OnDestroy()
        {
            if (Runner != null)
            {
                Runner.EventRaised -= Write;
                Runner.MatchRestarted -= Open;
            }
            Close();
        }

        void Open()
        {
            Close();
            try
            {
                Directory.CreateDirectory(Folder);
                CurrentFile = Path.Combine(Folder, "match-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv");
                _writer = new StreamWriter(CurrentFile);
                _writer.WriteLine("frame,round,event,fighter,target,move,p1_form,p2_form,score_p1,score_p2");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Match log disabled: " + e.Message);
                _writer = null;
            }
        }

        void Close()
        {
            if (_writer == null) return;
            _writer.Flush();
            _writer.Dispose();
            _writer = null;
        }

        void Write(MatchEvent e)
        {
            if (_writer == null) return;
            var s = Runner.State;
            _writer.WriteLine(string.Join(",",
                s.Frame, s.Round, e.Type, e.Fighter + 1, e.Target + 1, e.Move,
                s.Fighters[0].Form, s.Fighters[1].Form, s.Score[0], s.Score[1]));
            if (e.Type == MatchEventType.RoundOver || e.Type == MatchEventType.MatchOver) _writer.Flush();
        }
    }
}
