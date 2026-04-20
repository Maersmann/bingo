using System;
using System.Collections.Generic;

namespace Bingo
{
    public static class NumberBroadcastService
    {
        public static event Action<int>? NumberAdded;
        public static event Action<int>? NumberRemoved;

        private static readonly List<int> _selectedNumbers = new List<int>();
        private static readonly object _lock = new object();

        public static IReadOnlyList<int> SelectedNumbers
        {
            get
            {
                lock (_lock) { return _selectedNumbers.AsReadOnly(); }
            }
        }

        // Toggle number selection. Returns true if number is now selected, false if removed.
        public static bool ToggleNumber(int number)
        {
            Action<int>? added = null;
            Action<int>? removed = null;
            bool nowSelected;

            lock (_lock)
            {
                if (_selectedNumbers.Contains(number))
                {
                    _selectedNumbers.Remove(number);
                    nowSelected = false;
                    removed = NumberRemoved;
                }
                else
                {
                    _selectedNumbers.Add(number);
                    nowSelected = true;
                    added = NumberAdded;
                }
            }

            // invoke outside lock
            if (nowSelected)
                added?.Invoke(number);
            else
                removed?.Invoke(number);

            return nowSelected;
        }

        public static bool IsSelected(int number)
        {
            lock (_lock) { return _selectedNumbers.Contains(number); }
        }
    }
}
