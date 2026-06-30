using System;
using System.Collections.Generic;

namespace VRMIDIPiano
{
    public sealed class MidiLoopPlayback
    {
        private const float Epsilon = 0.0001f;

        private int nextEventIndex;
        private float cursorSeconds;

        public float CursorSeconds { get { return cursorSeconds; } }

        public void Reset(IList<MidiLoopEvent> events, float startSeconds)
        {
            cursorSeconds = Math.Max(0.0f, startSeconds);
            nextEventIndex = 0;

            if (events == null)
            {
                return;
            }

            while (nextEventIndex < events.Count
                && events[nextEventIndex].TimeSeconds + Epsilon < cursorSeconds)
            {
                nextEventIndex++;
            }
        }

        public void Advance(
            float deltaSeconds,
            float loopLengthSeconds,
            IList<MidiLoopEvent> events,
            Action<MidiLoopEvent> dispatch)
        {
            if (deltaSeconds <= 0.0f
                || loopLengthSeconds <= 0.0f
                || events == null
                || events.Count == 0
                || dispatch == null)
            {
                return;
            }

            if (cursorSeconds >= loopLengthSeconds)
            {
                cursorSeconds %= loopLengthSeconds;
                nextEventIndex = 0;
            }

            float remainingSeconds = deltaSeconds;
            while (remainingSeconds > Epsilon)
            {
                float secondsUntilWrap = loopLengthSeconds - cursorSeconds;
                float stepSeconds = Math.Min(remainingSeconds, secondsUntilWrap);
                float endSeconds = cursorSeconds + stepSeconds;

                DispatchUntil(endSeconds, events, dispatch);

                cursorSeconds = endSeconds;
                remainingSeconds -= stepSeconds;

                if (cursorSeconds >= loopLengthSeconds - Epsilon)
                {
                    cursorSeconds = 0.0f;
                    nextEventIndex = 0;
                }
            }
        }

        private void DispatchUntil(
            float endSeconds,
            IList<MidiLoopEvent> events,
            Action<MidiLoopEvent> dispatch)
        {
            while (nextEventIndex < events.Count
                && events[nextEventIndex].TimeSeconds <= endSeconds + Epsilon)
            {
                dispatch(events[nextEventIndex]);
                nextEventIndex++;
            }
        }
    }
}