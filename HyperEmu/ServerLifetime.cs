using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

// The kernel closes this session's private VIIPER server if HyperEmu crashes.
static class ServerLifetime
{
    [DllImport("kernel32.dll", SetLastError = true)] static extern SafeFileHandle CreateJobObjectW(IntPtr attr, IntPtr name);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(SafeFileHandle job, int kind, byte[] data, int size);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(SafeFileHandle job, SafeProcessHandle process);
    public static Process Own(Process process)
    {
        var job = CreateJobObjectW(IntPtr.Zero, IntPtr.Zero);
        try
        {
            // JOBOBJECT_EXTENDED_LIMIT_INFORMATION for this x64 build.
            byte[] limits = new byte[144]; BitConverter.GetBytes(0x2000).CopyTo(limits, 16);
            if (job.IsInvalid || !SetInformationJobObject(job, 9, limits, limits.Length) || !AssignProcessToJobObject(job, process.SafeHandle))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            process.Disposed += (_, _) => job.Dispose(); return process;
        }
        catch
        {
            job.Dispose();
            try { if (!process.HasExited) process.Kill(); } finally { process.Dispose(); }
            throw;
        }
    }
}
