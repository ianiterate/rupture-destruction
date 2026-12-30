// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Globalization;
using System.Net.Http;
using System.Threading.Tasks;

namespace Rupture.Editor
{
    /// <summary>
    /// Looks once a day whether there is a newer Rupture than the one that is installed. It reads one small public file, the one
    /// that holds the version number, and sends nothing about who asks or about the project.
    /// </summary>
    sealed class UpdateCheck
    {
        /// <summary>Where every version is listed, with what is new in it.</summary>
        internal const string Releases = "https://github.com/ianiterate/rupture-destruction/releases";

        /// <summary>What the switch says.</summary>
        internal const string SwitchWords = "Look for updates once a day";

        /// <summary>What is sent, for who wants to know before leaving it on.</summary>
        internal const string PrivacyWords = "This reads one file with the version number from GitHub. It sends nothing about you or your project.";

        const string OffNote = "Off", LookedNote = "Looked", NewestNote = "Newest", ToldNote = "Told";
        const double DaysBetween = 1.0;

        readonly IUpdateNotes notes;
        readonly Func<Task<string>> read;

        /// <summary>Initializes a new instance of the <see cref="UpdateCheck"/> class. Nothing is read yet.</summary>
        /// <param name="installed">The version that is installed.</param>
        /// <param name="notes">What it remembers.</param>
        /// <param name="read">Gets the text of the file with the newest version in it, or null if that did not work.</param>
        internal UpdateCheck(string installed, IUpdateNotes notes, Func<Task<string>> read)
        {
            Installed = installed ?? string.Empty;
            this.notes = notes;
            this.read = read;
        }

        /// <summary>The version that is installed.</summary>
        internal string Installed { get; }

        /// <summary>The newest version that was seen, or an empty text if none was.</summary>
        internal string Newest => notes.Read(NewestNote);

        /// <summary>Whether a newer version than the installed one was seen.</summary>
        internal bool IsBehind => IsNewer(Newest, Installed);

        /// <summary>Whether it looks by itself. On unless it was turned off.</summary>
        internal bool On
        {
            get => notes.Read(OffNote).Length == 0;
            set => notes.Write(OffNote, value ? string.Empty : "yes");
        }

        /// <summary>What there is to say: which version this is, and whether there is a newer one.</summary>
        internal string Words
        {
            get
            {
                if (IsBehind) return $"Rupture {Newest} is available. You have {Installed}.";
                return Newest.Length == 0 ? $"You have Rupture {Installed}." : $"You have Rupture {Installed}, the newest version.";
            }
        }

        /// <summary>Whether it is time to look by itself: it is on, and the last time was a day ago or more.</summary>
        /// <param name="now">The time now, UTC.</param>
        /// <returns>True if so.</returns>
        internal bool IsDue(DateTime now)
        {
            if (!On || Installed.Length == 0) return false;
            if (!long.TryParse(notes.Read(LookedNote), NumberStyles.Integer, CultureInfo.InvariantCulture, out long looked)) return true;
            // (A clock that was set back must not keep it from ever looking again.)
            return Math.Abs(new TimeSpan(now.Ticks - looked).TotalDays) >= DaysBetween;
        }

        /// <summary>Looks now.</summary>
        /// <param name="now">The time now, UTC.</param>
        /// <returns>False if the version could not be read: no network, for instance.</returns>
        internal async Task<bool> Look(DateTime now)
        {
            string found = VersionIn(await read());
            // (Also when it did not work: without a network it would try again after every compile.)
            notes.Write(LookedNote, now.Ticks.ToString(CultureInfo.InvariantCulture));
            if (found == null) return false;
            notes.Write(NewestNote, found);
            return true;
        }

        /// <summary>Whether a newer version is to be shown by itself: each is shown once.</summary>
        /// <returns>True the first time it is asked about a newer version.</returns>
        internal bool TellOnce()
        {
            if (!IsBehind || notes.Read(ToldNote) == Newest) return false;
            notes.Write(ToldNote, Newest);
            return true;
        }

        /// <summary>Gets a small text from the web.</summary>
        /// <param name="address">Its address.</param>
        /// <returns>The text, or null if it could not be had.</returns>
        internal static async Task<string> Download(string address)
        {
            const double Patience = 10.0;    // s
            const int Largest = 1 << 16;     // bytes
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(Patience), MaxResponseContentBufferSize = Largest };
                return await client.GetStringAsync(address);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                return null;
            }
        }

        /// <summary>The version that a package.json or a plugin.cfg names.</summary>
        /// <param name="text">What is in the file.</param>
        /// <returns>The version, or null if there is none in it.</returns>
        internal static string VersionIn(string text)
        {
            foreach (string line in (text ?? string.Empty).Split('\n'))
            {
                string[] parts = line.Split('"');
                // "version": "1.2.3",   or   version="1.2.3"
                string found = parts.Length >= 5 && parts[1] == "version" ? parts[3] : parts.Length >= 3 && parts[0].Trim() == "version=" ? parts[1] : null;
                if (found != null && Numbers(found) != null) return found;
            }
            return null;
        }

        /// <summary>Whether one version comes after another. 1.0.0-beta comes before 1.0.0.</summary>
        /// <param name="one">The version that may be newer.</param>
        /// <param name="other">The one to compare it with.</param>
        /// <returns>True if so; false too if one of them is no version.</returns>
        internal static bool IsNewer(string one, string other)
        {
            var a = Numbers(one);
            var b = Numbers(other);
            if (a == null || b == null) return false;
            int order = a.CompareTo(b);
            return order > 0 || (order == 0 && other.Contains('-') && !one.Contains('-'));
        }

        static Version Numbers(string version) =>
            Version.TryParse((version ?? string.Empty).Split('-')[0], out var numbers) && numbers.Build >= 0 ? numbers : null;
    }
}
