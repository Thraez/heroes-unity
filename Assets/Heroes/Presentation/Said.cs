using System;
using System.Collections.Generic;

namespace Heroes.Presentation
{
    /// <summary>
    /// A text the screen shows every frame, put together again only when what it says changes. The screen is redrawn from state each
    /// frame, and building the same words sixty times a second was most of the fight's garbage. Use: if (said.New(what it depends on)) said.text = ...;
    /// </summary>
    struct Said<T> where T : IEquatable<T>
    {
        T key; public string text;
        public bool New(T now) { if (text != null && key.Equals(now)) return false; key = now; return true; }
    }

    /// <summary>Short words made from a fixed set of others (a hero's first name, an icon's file name), each made once.</summary>
    sealed class WordBook
    {
        readonly Dictionary<string, string> made = new Dictionary<string, string>(); readonly Func<string, string> make;
        public WordBook(Func<string, string> make) { this.make = make; }
        public string this[string from] { get { if (from == null) return make(null); if (!made.TryGetValue(from, out var s)) made[from] = s = make(from); return s; } }
    }
}
