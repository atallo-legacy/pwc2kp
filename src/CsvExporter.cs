using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace FullExportPwc
{
    /// <summary>
    /// Exports every group of Password Corral to a CSV file with these columns and no header:
    /// group, title, username, password, URL, notes, date, expiration date.
    /// </summary>
    internal static class CsvExporter
    {
        // Password Corral doesn't tell when it has finished showing the entries of a group
        private const int GroupLoadTime = 2000;

        private const string EntryDate = "1970-01-01";

        /// <returns>The number of exported entries.</returns>
        internal static int Export(string fileName, IProgress<string> progress, CancellationToken cancellation)
        {
            using (PasswordCorralWindow window = PasswordCorralWindow.Find())
            {
                StreamWriter writer = new StreamWriter(fileName, false, new UTF8Encoding(false));
                try
                {
                    using (writer)
                    {
                        return Export(window, writer, progress, cancellation);
                    }
                }
                catch
                {
                    // An incomplete file could be mistaken for a good one, and it has passwords in it
                    File.Delete(fileName);
                    throw;
                }
            }
        }

        private static int Export(PasswordCorralWindow window, TextWriter writer, IProgress<string> progress,
            CancellationToken cancellation)
        {
            List<KeyValuePair<PasswordGroup, PasswordEntry>> entries =
                new List<KeyValuePair<PasswordGroup, PasswordEntry>>();
            List<PasswordGroup> groups = window.GetGroups();

            for (int i = 0; i < groups.Count; i++)
            {
                PasswordGroup group = groups[i];
                progress.Report("Exporting group " + (i + 1) + " of " + groups.Count + "...");

                window.SelectGroup(group);
                if (cancellation.WaitHandle.WaitOne(GroupLoadTime)) cancellation.ThrowIfCancellationRequested();

                foreach (PasswordEntry entry in window.ReadEntries())
                {
                    cancellation.ThrowIfCancellationRequested();
                    window.CheckGroup(group);
                    entries.Add(new KeyValuePair<PasswordGroup, PasswordEntry>(group, entry));
                }

                // Also when there are no entries: the group may be empty or Password Corral may be locked
                window.CheckGroup(group);
            }

            // All the dates are needed to know their format
            ExpirationParser expirations = new ExpirationParser(entries.Select(e => e.Value.Expiration));
            foreach (KeyValuePair<PasswordGroup, PasswordEntry> entry in entries)
            {
                writer.WriteLine(ToCsvLine(entry.Key.Path, entry.Value, expirations));
            }

            return entries.Count;
        }

        internal static string ToCsvLine(string groupPath, PasswordEntry entry, ExpirationParser expirations)
        {
            string username = entry.Username.Trim();
            string email = entry.Email.Trim();
            string notes = entry.Notes.Trim();

            // KeePass has no email field: use it as the username or add it to the notes,
            // unless it only repeats something that is already exported
            if (groupPath.EndsWith(email, StringComparison.Ordinal) || email == username) email = "";
            if (notes == email || notes == username) notes = "";

            if (username == "")
            {
                username = email;
            }
            else if (email != "")
            {
                notes = ("email: " + email + Environment.NewLine + notes).Trim();
            }

            string expiration;
            if (!expirations.TryParse(entry.Expiration, out expiration))
            {
                // Don't lose a date that can't be understood
                notes = (notes + Environment.NewLine + "expiration: " + entry.Expiration.Trim()).Trim();
            }

            // The password is not trimmed: its spaces are part of it
            string[] fields =
            {
                groupPath, entry.Description.Trim(), username, entry.Password, entry.Url.Trim(), notes, EntryDate,
                expiration
            };
            return string.Join(",", fields.Select(Quote));
        }

        private static string Quote(string field)
        {
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }
    }
}
