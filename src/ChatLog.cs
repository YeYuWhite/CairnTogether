using System;
using System.Collections.Generic;
using System.Text;

namespace TeamChat {
    internal static class ChatText {
        public const int Limit = 160;
        public static string Clean(string raw, int limit = Limit) {
            if (string.IsNullOrEmpty(raw)) return "";
            var s = new StringBuilder(limit);
            for (int i = 0; i < raw.Length && s.Length < limit; i++) {
                char c = raw[i];
                if (char.IsHighSurrogate(c) && i+1 < raw.Length && char.IsLowSurrogate(raw[i+1])) {
                    if (s.Length+2 > limit) break;
                    s.Append(c).Append(raw[++i]);
                } else if (char.IsControl(c) || c == '\u2028' || c == '\u2029') s.Append(' ');
                else if (!char.IsSurrogate(c) && !(c >= '\u202a' && c <= '\u202e') && !(c >= '\u2066' && c <= '\u2069')) s.Append(c);
            }
            return s.ToString().Trim();
        }
        public static string Backspace(string s) {
            if (s.Length == 0) return s;
            return s.Substring(0,s.Length - (s.Length > 1 && char.IsSurrogatePair(s,s.Length-2) ? 2 : 1));
        }
    }
    internal sealed class ChatLog {
        internal sealed class Line {
            internal int Actor;
            internal string Name, Text;
            internal float At;
            internal bool Bubble;
        }
        internal readonly List<Line> Lines = new List<Line>();
        internal void Add(int actor, string name, string text, float now) {
            text = ChatText.Clean(text);
            if (text.Length == 0) return;
            foreach (var item in Lines) if (item.Actor == actor) item.Bubble = false;
            if (Lines.Count >= 30) Lines.RemoveAt(0);
            Lines.Add(new Line { Actor=actor, Name=ChatText.Clean(name,28), Text=text, At=now, Bubble=actor>0 });
        }
        internal static float Alpha(float age, float lifetime) => Math.Max(0f,Math.Min(1f,(lifetime-age)/.65f));
    }
}
