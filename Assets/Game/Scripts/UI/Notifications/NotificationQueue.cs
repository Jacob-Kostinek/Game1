using System;
using System.Collections.Generic;

namespace InfinityForge.UI
{
    /// <summary>How a notification looks (its accent colour and icon tint).</summary>
    public enum NotificationKind { Info = 0, Good = 1, Bad = 2, Money = 3, Major = 4 }

    /// <summary>How long it stays and whether it may be dropped when the stack is full. Values are not saved.</summary>
    public enum NotificationPriority { Low = 0, Normal = 1, High = 2, Critical = 3 }

    public sealed class Notification
    {
        public string Key;
        public string Title;
        public string Body;
        public string Icon;
        public NotificationKind Kind;
        public NotificationPriority Priority;
        public int Count = 1;
        public double Amount;
        public float Born;
        public float Expires;
        /// <summary>Optional tint for the title (for example a rarity colour as #RRGGBB). Null = default.</summary>
        public string TitleColorHex;
        internal Func<int, double, string> Formatter;

        public string DisplayTitle => Count > 1 && Formatter == null ? $"{Title}  x{Count}" : Title;
    }

    /// <summary>
    /// The logic of the notification system (pure C#, no Unity objects, covered by UiSelfTest). Rules:
    /// - a notification with the same key as one still showing is MERGED into it (count and amount add up, its timer restarts),
    ///   so a burst of 30 pickups is one line, not 30;
    /// - at most MaxVisible show at once; when full the lowest-priority (then oldest) one is dropped, but never one of higher
    ///   priority than the newcomer: a Low notification arriving when everything showing is more important is simply not shown;
    /// - higher priorities stay longer, so rare loot and major unlocks are more significant than routine messages.
    /// It never touches gameplay.
    /// </summary>
    public sealed class NotificationQueue
    {
        private readonly List<Notification> active = new List<Notification>();

        public int MaxVisible { get; }
        public int Version { get; private set; }
        public int DroppedCount { get; private set; }
        public int MergedCount { get; private set; }
        public IReadOnlyList<Notification> Active => active;

        public NotificationQueue(int maxVisible = 4) => MaxVisible = Math.Max(1, maxVisible);

        public static float Duration(NotificationPriority priority, NotificationKind kind)
        {
            float seconds;
            switch (priority)
            {
                case NotificationPriority.Low: seconds = 2.5f; break;
                case NotificationPriority.High: seconds = 5f; break;
                case NotificationPriority.Critical: seconds = 7f; break;
                default: seconds = 3.5f; break;
            }
            return kind == NotificationKind.Major ? seconds + 1.5f : seconds;
        }

        public Notification Post(float now, string key, string title, string body, NotificationKind kind, NotificationPriority priority,
            string icon, double amount = 0d, Func<int, double, string> formatter = null, string titleColorHex = null)
        {
            if (string.IsNullOrEmpty(key)) key = title;

            for (int i = 0; i < active.Count; i++)
            {
                Notification existing = active[i];
                if (existing.Key != key) continue;

                existing.Count++;
                existing.Amount += amount;
                existing.Formatter = formatter ?? existing.Formatter;
                existing.Body = existing.Formatter != null ? existing.Formatter(existing.Count, existing.Amount) : body;
                if (priority > existing.Priority) existing.Priority = priority;
                existing.Expires = now + Duration(existing.Priority, existing.Kind);
                MergedCount++;
                Version++;
                return existing;
            }

            if (active.Count >= MaxVisible)
            {
                int victim = -1;
                for (int i = 0; i < active.Count; i++)
                {
                    if (active[i].Priority > priority) continue;
                    if (victim < 0 || active[i].Priority < active[victim].Priority
                        || (active[i].Priority == active[victim].Priority && active[i].Born < active[victim].Born)) victim = i;
                }
                if (victim < 0) { DroppedCount++; return null; }
                active.RemoveAt(victim);
                DroppedCount++;
            }

            var n = new Notification
            {
                Key = key, Title = title, Icon = icon, Kind = kind, Priority = priority, Amount = amount, Born = now,
                Expires = now + Duration(priority, kind), Formatter = formatter, TitleColorHex = titleColorHex
            };
            n.Body = formatter != null ? formatter(1, amount) : body;
            active.Add(n);
            Version++;
            return n;
        }

        /// <summary>Removes expired notifications. Returns true when something was removed.</summary>
        public bool Tick(float now)
        {
            bool changed = false;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (now < active[i].Expires) continue;
                active.RemoveAt(i);
                changed = true;
            }
            if (changed) Version++;
            return changed;
        }

        public void Clear()
        {
            if (active.Count == 0) return;
            active.Clear();
            Version++;
        }
    }
}
