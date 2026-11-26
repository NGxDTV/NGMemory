using System;
using System.Collections.Generic;
using NGMemory.Hooks;

namespace NGMemory.Listening
{
    internal sealed class ButtonClickArbiter
    {
        private readonly Queue<Candidate> candidates = new Queue<Candidate>();
        private readonly IntPtr button;
        private readonly TimeSpan window;
        private readonly Action<ButtonClick> report;
        private HookThread thread;
        private bool merges;
        private bool confirmedByEvent;

        internal ButtonClickArbiter(IntPtr button, TimeSpan window, Action<ButtonClick> report)
        {
            this.button = button;
            this.window = window;
            this.report = report;
        }

        internal void Bind(HookThread hookThread, bool mergeBothWays)
        {
            thread = hookThread;
            merges = mergeBothWays;
        }

        internal void Input(ButtonClickSource source, uint time)
        {
            var click = new ButtonClick(button, source, HookClock.ToTimestamp(time));

            if (!merges)
            {
                report(click);

                return;
            }

            var candidate = new Candidate(click, !confirmedByEvent);

            if (candidate.Reported) report(click);

            candidates.Enqueue(candidate);
            thread.Post(() => Expire(candidate), window);
        }

        internal void Invoked(uint time)
        {
            var click = new ButtonClick(button, ButtonClickSource.InvokedEvent, HookClock.ToTimestamp(time));

            if (!merges)
            {
                report(click);

                return;
            }

            confirmedByEvent = true;

            if (candidates.Count == 0 || !candidates.Dequeue().Reported) report(click);
        }

        internal void Flush()
        {
            while (candidates.Count > 0) Release(candidates.Dequeue());
        }

        private void Expire(Candidate candidate)
        {
            if (!candidates.Contains(candidate)) return;

            Candidate expired;

            do
            {
                expired = candidates.Dequeue();
                Release(expired);
            }
            while (expired != candidate);
        }

        private void Release(Candidate candidate)
        {
            if (!candidate.Reported) report(candidate.Click);
        }

        private sealed class Candidate
        {
            internal Candidate(ButtonClick click, bool reported)
            {
                Click = click;
                Reported = reported;
            }

            internal ButtonClick Click { get; }

            internal bool Reported { get; }
        }
    }
}
