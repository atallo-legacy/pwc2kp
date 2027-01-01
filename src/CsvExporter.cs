using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace FullExportPwc
{
    /// <summary>
    /// Exports every group of Password Corral to a CSV file with these columns and no header:
    /// group, title, username, password, URL, notes, date.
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
            int exported = 0;
            var groups = window.GetGroups();

            for (int i = 0; i < groups.Count; i++)
            {
                PasswordGroup group = groups[i];
                progress.Report("Exporting group " + (i + 1) + " of " + groups.Count + "...");

                window.SelectGroup(group);
                if (cancellation.WaitHandle.WaitOne(GroupLoadTime)) cancellation.ThrowIfCancellationRequested();

                foreach (PasswordEntry entry in window.ReadEntries())
                {
                    cancellation.ThrowIfCancellationRequested();

                    // Otherwise the entry would be exported to the wrong group
                    if (!window.IsSelected(group))
                    {
                        throw new InvalidOperationException("The selected group changed during the export." +
                            Environment.NewLine + "Don't use Password Corral until the export has finished.");
                    }

                    writer.WriteLine(ToCsvLine(group.Path, entry));
                    exported++;
                }
            }

            return exported;
        }

        internal static string ToCsvLine(string groupPath, PasswordEntry entry)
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

            // The password is not trimmed: its spaces are part of it
            string[] fields =
            {
                groupPath, entry.Description.Trim(), username, entry.Password, entry.Url.Trim(), notes, EntryDate
            };
            return string.Join(",", fields.Select(Quote));
        }

        private static string Quote(string field)
        {
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }
    }
}
