using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace FullExportPwc
{
    /// <summary>
    /// A group (folder) of Password Corral.
    /// </summary>
    internal sealed class PasswordGroup
    {
        internal IntPtr Handle;
        internal string Name;
        internal string Path;
    }

    /// <summary>
    /// An entry of Password Corral, exactly as it is shown in its window.
    /// </summary>
    internal sealed class PasswordEntry
    {
        internal string Description;
        internal string Username;
        internal string Password;
        internal string Url;
        internal string Email;
        internal string Expiration;
        internal string Notes;
    }

    /// <summary>
    /// Reads groups and entries from the main window of a running Password Corral.
    /// </summary>
    internal sealed class PasswordCorralWindow : IDisposable
    {
        private const string WindowTitle = "Password Corral";
        private const string RootGroup = "Root";

        private const uint MessageTimeout = 30000;
        private const uint ProbeTimeout = 1000;
        private const int SelectionTimeout = 5000;

        private const int TextOffset = 256;
        private const int InitialTextLength = 4096;
        private const int MaxTextLength = 1024 * 1024;

        private const int VK_UP = 0x26;
        private const int VK_DOWN = 0x28;
        private const int ScanUp = 0x48;
        private const int ScanDown = 0x50;

        private readonly uint processId;
        private readonly IntPtr tree;
        private readonly IntPtr list;
        private readonly IntPtr notes;
        private RemoteMemory memory;

        private PasswordCorralWindow(IntPtr window, IntPtr tree, IntPtr list, IntPtr notes)
        {
            this.tree = tree;
            this.list = list;
            this.notes = notes;
            NativeMethods.GetWindowThreadProcessId(window, out processId);
            memory = new RemoteMemory(processId, TextOffset + InitialTextLength);
        }

        /// <summary>
        /// Finds the main window. Other windows can have the same title (a browser, a folder, the
        /// login dialog...), so it must also contain the group tree, the entry list and the notes.
        /// </summary>
        internal static PasswordCorralWindow Find()
        {
            List<IntPtr> candidates = new List<IntPtr>();
            NativeMethods.EnumWindows((hWnd, lParam) =>
            {
                if (GetTitle(hWnd).StartsWith(WindowTitle, StringComparison.OrdinalIgnoreCase)) candidates.Add(hWnd);
                return true;
            }, IntPtr.Zero);

            foreach (IntPtr window in candidates)
            {
                List<IntPtr> children = GetChildren(window);
                IntPtr tree = FindControl(children, NativeMethods.TVM_GETCOUNT, "TreeView");
                IntPtr list = FindControl(children, NativeMethods.LVM_GETITEMCOUNT, "ListView");
                IntPtr notes = FindControl(children, NativeMethods.EM_GETLINECOUNT, "Edit", "Memo", "TextBox");

                if (tree != IntPtr.Zero && list != IntPtr.Zero && notes != IntPtr.Zero)
                {
                    if (!NativeMethods.IsWindowEnabled(tree))
                    {
                        throw new InvalidOperationException("Password Corral is locked." + Environment.NewLine +
                            "Unlock it and try again.");
                    }

                    return new PasswordCorralWindow(window, tree, list, notes);
                }
            }

            throw new InvalidOperationException("The Password Corral window was not found." + Environment.NewLine +
                "Open Password Corral, log in and try again.");
        }

        /// <summary>
        /// All the groups, in the order they are shown.
        /// </summary>
        internal List<PasswordGroup> GetGroups()
        {
            List<PasswordGroup> groups = new List<PasswordGroup>();
            AddGroups(groups, GetTreeItem(NativeMethods.TVGN_ROOT, IntPtr.Zero), RootGroup);
            return groups;
        }

        /// <summary>
        /// Selects a group so that Password Corral shows its entries.
        /// </summary>
        internal void SelectGroup(PasswordGroup group)
        {
            Send(tree, NativeMethods.TVM_SELECTITEM, NativeMethods.TVGN_CARET, group.Handle);

            // Moving to a neighbour and back makes Password Corral see a selection made with the
            // keyboard. The last group has nothing below it, so it must go up and then down.
            IntPtr next = GetTreeItem(NativeMethods.TVGN_NEXTVISIBLE, group.Handle);
            IntPtr previous = GetTreeItem(NativeMethods.TVGN_PREVIOUSVISIBLE, group.Handle);

            if (next != IntPtr.Zero)
            {
                PressKey(VK_DOWN, ScanDown, next, group);
                PressKey(VK_UP, ScanUp, group.Handle, group);
            }
            else if (previous != IntPtr.Zero)
            {
                PressKey(VK_UP, ScanUp, previous, group);
                PressKey(VK_DOWN, ScanDown, group.Handle, group);
            }
            else
            {
                Send(tree, NativeMethods.TVM_SELECTITEM, NativeMethods.TVGN_CARET, IntPtr.Zero);
                Send(tree, NativeMethods.TVM_SELECTITEM, NativeMethods.TVGN_CARET, group.Handle);
            }
        }

        /// <summary>
        /// Checks that the entries shown are still those of the group. If not, they would be exported
        /// to the wrong group, or silently left out: Password Corral empties the list when it locks.
        /// </summary>
        internal void CheckGroup(PasswordGroup group)
        {
            if (!NativeMethods.IsWindowEnabled(tree) || GetTreeText(group.Handle) != group.Name)
            {
                throw new InvalidOperationException("Password Corral was locked during the export." +
                    Environment.NewLine + "Unlock it, increase or disable its time-out and try again.");
            }

            if (GetTreeItem(NativeMethods.TVGN_CARET, IntPtr.Zero) != group.Handle)
            {
                throw new InvalidOperationException("The selected group changed during the export." +
                    Environment.NewLine + "Don't use Password Corral until the export has finished.");
            }
        }

        /// <summary>
        /// The entries of the selected group.
        /// </summary>
        internal IEnumerable<PasswordEntry> ReadEntries()
        {
            int count = Send(list, NativeMethods.LVM_GETITEMCOUNT, 0, IntPtr.Zero).ToInt32();

            for (int i = 0; i < count; i++)
            {
                SetEntrySelected(i, false);
            }

            for (int i = 0; i < count; i++)
            {
                // The notes are only shown for the selected entry
                SetEntrySelected(i, true);

                PasswordEntry entry = new PasswordEntry
                {
                    Description = GetListText(i, 0),
                    Username = GetListText(i, 1),
                    Password = GetListText(i, 2),
                    Url = GetListText(i, 3),
                    Email = GetListText(i, 4),
                    Expiration = GetListText(i, 5),
                    Notes = GetNotes()
                };

                SetEntrySelected(i, false);
                yield return entry;
            }
        }

        public void Dispose()
        {
            memory.Dispose();
        }

        private void AddGroups(List<PasswordGroup> groups, IntPtr item, string parentPath)
        {
            while (item != IntPtr.Zero)
            {
                // "/" separates groups in the exported path, so it can't be part of a name
                string name = GetTreeText(item);
                string path = parentPath + "/" + name.Trim().Replace('/', '-');
                groups.Add(new PasswordGroup { Handle = item, Name = name, Path = path });

                Send(tree, NativeMethods.TVM_EXPAND, NativeMethods.TVE_EXPAND, item);
                AddGroups(groups, GetTreeItem(NativeMethods.TVGN_CHILD, item), path);

                item = GetTreeItem(NativeMethods.TVGN_NEXT, item);
            }
        }

        private IntPtr GetTreeItem(int relation, IntPtr item)
        {
            return Send(tree, NativeMethods.TVM_GETNEXTITEM, relation, item);
        }

        private void PressKey(int key, int scanCode, IntPtr expectedItem, PasswordGroup group)
        {
            int extendedKey = 1 | (scanCode << 16) | (1 << 24);
            NativeMethods.PostMessage(tree, NativeMethods.WM_KEYDOWN, new IntPtr(key), new IntPtr(extendedKey));
            NativeMethods.PostMessage(tree, NativeMethods.WM_KEYUP, new IntPtr(key),
                new IntPtr(extendedKey | unchecked((int)0xC0000000)));

            Stopwatch elapsed = Stopwatch.StartNew();
            while (GetTreeItem(NativeMethods.TVGN_CARET, IntPtr.Zero) != expectedItem)
            {
                if (elapsed.ElapsedMilliseconds > SelectionTimeout)
                {
                    throw new InvalidOperationException("Could not select the group \"" + group.Path + "\".");
                }

                Thread.Sleep(20);
            }
        }

        private void SetEntrySelected(int index, bool selected)
        {
            memory.Write(new NativeMethods.LVITEM
            {
                stateMask = NativeMethods.LVIS_SELECTED,
                state = selected ? NativeMethods.LVIS_SELECTED : 0
            });
            Send(list, NativeMethods.LVM_SETITEMSTATE, index, memory.Address);
        }

        private string GetListText(int index, int column)
        {
            return GetItemText((buffer, length) =>
            {
                memory.Write(new NativeMethods.LVITEM
                {
                    mask = NativeMethods.LVIF_TEXT,
                    iItem = index,
                    iSubItem = column,
                    pszText = buffer,
                    cchTextMax = length
                });
                if (Send(list, NativeMethods.LVM_GETITEMA, 0, memory.Address) == IntPtr.Zero)
                {
                    throw new InvalidOperationException("Could not read an entry of Password Corral.");
                }
                return memory.Read<NativeMethods.LVITEM>().pszText;
            });
        }

        private string GetTreeText(IntPtr item)
        {
            return GetItemText((buffer, length) =>
            {
                memory.Write(new NativeMethods.TVITEM
                {
                    mask = NativeMethods.TVIF_TEXT,
                    hItem = item,
                    pszText = buffer,
                    cchTextMax = length
                });
                if (Send(tree, NativeMethods.TVM_GETITEMA, 0, memory.Address) == IntPtr.Zero)
                {
                    throw new InvalidOperationException("Could not read a group of Password Corral.");
                }
                return memory.Read<NativeMethods.TVITEM>().pszText;
            });
        }

        /// <summary>
        /// Runs a request that fills the buffer, with a bigger buffer each time the text doesn't fit.
        /// </summary>
        /// <param name="request">Receives the buffer and its length, returns where the text is.</param>
        private string GetItemText(Func<IntPtr, int, IntPtr> request)
        {
            while (true)
            {
                int length = memory.Size - TextOffset;
                IntPtr address = request(IntPtr.Add(memory.Address, TextOffset), length);
                if (address == IntPtr.Zero) return "";

                string text = memory.ReadAnsiString(address, length);
                if (Encoding.Default.GetByteCount(text) < length - 1) return text;

                if (length >= MaxTextLength)
                {
                    throw new InvalidOperationException("A text of Password Corral is too long.");
                }

                RemoteMemory bigger = new RemoteMemory(processId, TextOffset + length * 4);
                memory.Dispose();
                memory = bigger;
            }
        }

        private string GetNotes()
        {
            int length = Send(notes, NativeMethods.WM_GETTEXTLENGTH, 0, IntPtr.Zero).ToInt32();
            StringBuilder text = new StringBuilder(length + 1);
            IntPtr result;
            if (NativeMethods.SendMessageTimeout(notes, NativeMethods.WM_GETTEXT, new IntPtr(text.Capacity), text,
                NativeMethods.SMTO_ABORTIFHUNG, MessageTimeout, out result) == IntPtr.Zero)
            {
                throw NotResponding();
            }

            return text.ToString();
        }

        private static IntPtr Send(IntPtr hWnd, uint message, int wParam, IntPtr lParam)
        {
            IntPtr result;
            if (NativeMethods.SendMessageTimeout(hWnd, message, new IntPtr(wParam), lParam,
                NativeMethods.SMTO_ABORTIFHUNG, MessageTimeout, out result) == IntPtr.Zero)
            {
                throw NotResponding();
            }

            return result;
        }

        private static InvalidOperationException NotResponding()
        {
            return new InvalidOperationException(
                "Password Corral does not respond (error " + Marshal.GetLastWin32Error() + ")." + Environment.NewLine +
                "Check that it is still open, and that it is not running as administrator.");
        }

        /// <summary>
        /// Finds a control by its class name or, if it has an unusual one, by the message it answers to.
        /// </summary>
        private static IntPtr FindControl(List<IntPtr> controls, uint countMessage, params string[] classNames)
        {
            IntPtr control = controls.FirstOrDefault(c =>
                classNames.Any(name => GetClass(c).IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0));

            return control != IntPtr.Zero
                ? control
                : controls.FirstOrDefault(c => Answers(c, countMessage));
        }

        private static bool Answers(IntPtr control, uint countMessage)
        {
            IntPtr count;
            return NativeMethods.SendMessageTimeout(control, countMessage, IntPtr.Zero, IntPtr.Zero,
                NativeMethods.SMTO_ABORTIFHUNG, ProbeTimeout, out count) != IntPtr.Zero && count != IntPtr.Zero;
        }

        private static List<IntPtr> GetChildren(IntPtr window)
        {
            List<IntPtr> children = new List<IntPtr>();
            NativeMethods.EnumChildWindows(window, (hWnd, lParam) =>
            {
                if (NativeMethods.GetParent(hWnd) == window) children.Add(hWnd);
                return true;
            }, IntPtr.Zero);
            return children;
        }

        private static string GetTitle(IntPtr hWnd)
        {
            StringBuilder title = new StringBuilder(256);
            NativeMethods.GetWindowText(hWnd, title, title.Capacity);
            return title.ToString();
        }

        private static string GetClass(IntPtr hWnd)
        {
            StringBuilder name = new StringBuilder(257);
            NativeMethods.GetClassName(hWnd, name, name.Capacity);
            return name.ToString();
        }
    }
}
