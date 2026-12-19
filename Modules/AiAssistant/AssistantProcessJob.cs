using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Spawacz_DevTools
{
	internal sealed class AssistantProcessJob : IDisposable
	{
		private readonly SafeFileHandle _handle;

		public AssistantProcessJob()
		{
			_handle = CreateJobObject(IntPtr.Zero, null);
			if (_handle.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not create the assistant process job.");
			var limits = new ExtendedLimits();
			limits.Basic.LimitFlags = 0x2000; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
			if (!SetInformationJobObject(_handle, 9, ref limits, (uint)Marshal.SizeOf<ExtendedLimits>()))
			{
				int error = Marshal.GetLastWin32Error();
				_handle.Dispose();
				throw new Win32Exception(error, "Could not configure assistant process cleanup.");
			}
		}

		public void Add(Process process)
		{
			if (!AssignProcessToJobObject(_handle, process.Handle))
				throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not bind the assistant process to DevTools.");
		}

		public void Dispose() => _handle.Dispose();

		[StructLayout(LayoutKind.Sequential)]
		private struct BasicLimits
		{
			public long ProcessUserTime, JobUserTime;
			public uint LimitFlags;
			public UIntPtr MinimumWorkingSet, MaximumWorkingSet;
			public uint ActiveProcessLimit;
			public UIntPtr Affinity;
			public uint PriorityClass, SchedulingClass;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct IoCounters
		{
			public ulong ReadOperations, WriteOperations, OtherOperations, ReadBytes, WriteBytes, OtherBytes;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct ExtendedLimits
		{
			public BasicLimits Basic;
			public IoCounters Io;
			public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemory, PeakJobMemory;
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern SafeFileHandle CreateJobObject(IntPtr attributes, string name);

		[DllImport("kernel32.dll", SetLastError = true)]
		private static extern bool SetInformationJobObject(SafeFileHandle job, int informationClass, ref ExtendedLimits information, uint length);

		[DllImport("kernel32.dll", SetLastError = true)]
		private static extern bool AssignProcessToJobObject(SafeFileHandle job, IntPtr process);
	}
}
