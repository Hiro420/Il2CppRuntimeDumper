using System.Runtime.InteropServices;

namespace Il2CppRuntimeDumper;

public static partial class Win32Api
{
	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	public delegate uint ThreadStartRoutine();

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern IntPtr CreateThread(
		IntPtr lpThreadAttributes,
		uint dwStackSize,
		ThreadStartRoutine lpStartAddress,
		IntPtr lpParameter,
		uint dwCreationFlags,
		out uint lpThreadId
	);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool CloseHandle(IntPtr hObject);

	[DllImport("kernel32.dll")]
	public static extern bool AllocConsole();

	[DllImport("kernel32.dll")]
	public static extern IntPtr GetModuleHandle(string lpModuleName);

	[StructLayout(LayoutKind.Sequential)]
	public struct MEMORY_BASIC_INFORMATION
	{
		public IntPtr BaseAddress;
		public IntPtr AllocationBase;
		public uint AllocationProtect;
		public IntPtr RegionSize;
		public uint State;
		public uint Protect;
		public uint Type;
	}

	[LibraryImport("kernel32.dll")]
	private static partial int VirtualQuery(IntPtr lpAddress, ref MEMORY_BASIC_INFORMATION lpBuffer, uint dwLength);

	private const uint MEM_COMMIT = 0x1000;
	private const uint PAGE_NOACCESS = 0x01;
	private const uint PAGE_GUARD = 0x100;


	public static unsafe bool IsAddressReadable(IntPtr address)
	{
		MEMORY_BASIC_INFORMATION mbi = new MEMORY_BASIC_INFORMATION();
		int result = VirtualQuery(address, ref mbi, (uint)sizeof(MEMORY_BASIC_INFORMATION));
		if (result == 0)
		{
			return false;
		}

		return (mbi.State == MEM_COMMIT) &&
			   (mbi.Protect != PAGE_NOACCESS) &&
			   (mbi.Protect != PAGE_GUARD);
	}
}