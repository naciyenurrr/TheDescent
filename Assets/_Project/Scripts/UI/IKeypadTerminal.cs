namespace TheDescent.UI
{
    /// <summary>Anything that can be operated from <see cref="KeypadUI"/>: a code is typed and submitted.</summary>
    public interface IKeypadTerminal
    {
        bool Solved { get; }
        /// <summary>Digits expected by the current entry (may change between stages).</summary>
        int CodeLength { get; }
        /// <summary>What to type now (shown under the feedback line).</summary>
        string Instruction { get; }
        string StatusText();
        /// <summary>Returns the feedback line; <paramref name="alarm"/> closes the keypad and sends the player away.</summary>
        string Submit(string code, out bool alarm);
    }
}
