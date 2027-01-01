using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace FullExportPwc
{
    /// <summary>
    /// A memory block inside another process, used to exchange structures and text with its controls.
    /// </summary>
    internal sealed class RemoteMemory : IDisposable
    {
        private const int PageSize = 4096;

        private readonly IntPtr process;

        internal RemoteMemory(uint processId, int size)
        {
            Size = size;
            process = NativeMethods.OpenProcess(
                NativeMethods.PROCESS_VM_OPERATION | NativeMethods.PROCESS_VM_READ | NativeMethods.PROCESS_VM_WRITE,
                false, processId);

            if (process == IntPtr.Zero)
            {
                throw new InvalidOperationException(
                    "Could not access Password Corral (error " + Marshal.GetLastWin32Error() + ")." + Environment.NewLine +
                    "If it is running as administrator, run this program as administrator too.");
            }

            Address = NativeMethods.VirtualAllocEx(process, IntPtr.Zero, new UIntPtr((uint)size),
                NativeMethods.MEM_COMMIT | NativeMethods.MEM_RESERVE, NativeMethods.PAGE_READWRITE);

            if (Address == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();
                NativeMethods.CloseHandle(process);
                throw new InvalidOperationException("Could not reserve memory in Password Corral (error " + error + ").");
            }
        }

        internal IntPtr Address { get; }

        internal int Size { get; }

        internal void Write<T>(T structure) where T : struct
        {
            byte[] data = new byte[Marshal.SizeOf(typeof(T))];
            GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                Marshal.StructureToPtr(structure, handle.AddrOfPinnedObject(), false);
            }
            finally
            {
                handle.Free();
            }

            if (!NativeMethods.WriteProcessMemory(process, Address, data, new UIntPtr((uint)data.Length), IntPtr.Zero))
            {
                throw new InvalidOperationException(
                    "Could not write to Password Corral (error " + Marshal.GetLastWin32Error() + ").");
            }
        }

        internal T Read<T>() where T : struct
        {
            byte[] data = ReadBytes(Address, Marshal.SizeOf(typeof(T)));
            GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                return (T)Marshal.PtrToStructure(handle.AddrOfPinnedObject(), typeof(T));
            }
            finally
            {
                handle.Free();
            }
        }

        /// <summary>
        /// Reads a null-terminated ANSI string. It never reads past the page that holds the
        /// terminator, because controls may return a pointer to their own memory.
        /// </summary>
        internal string ReadAnsiString(IntPtr address, int maxLength)
        {
            List<byte> text = new List<byte>();
            long position = address.ToInt64();

            while (text.Count < maxLength)
            {
                int length = Math.Min(PageSize - (int)(position % PageSize), maxLength - text.Count);
                byte[] chunk = ReadBytes(new IntPtr(position), length);
                int end = Array.IndexOf(chunk, (byte)0);

                if (end >= 0)
                {
                    Array.Resize(ref chunk, end);
                    text.AddRange(chunk);
                    break;
                }

                text.AddRange(chunk);
                position += length;
            }

            return Encoding.Default.GetString(text.ToArray());
        }

        public void Dispose()
        {
            NativeMethods.VirtualFreeEx(process, Address, UIntPtr.Zero, NativeMethods.MEM_RELEASE);
            NativeMethods.CloseHandle(process);
        }

        private byte[] ReadBytes(IntPtr address, int length)
        {
            byte[] data = new byte[length];
            if (!NativeMethods.ReadProcessMemory(process, address, data, new UIntPtr((uint)length), IntPtr.Zero))
            {
                throw new InvalidOperationException(
                    "Could not read from Password Corral (error " + Marshal.GetLastWin32Error() + ").");
            }

            return data;
        }
    }
}
