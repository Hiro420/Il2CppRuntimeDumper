using Il2CppRuntimeDumper.Dumper;
using Il2CppRuntimeDumper.Il2Cpp;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static Il2CppRuntimeDumper.Win32Api;

namespace Il2CppRuntimeDumper;

public class Program
{
	public static IntPtr ModuleHandle = IntPtr.Zero;
	public static bool isGuiReady = false;

	private static uint RunThread()
	{
		Run();
		return 0;
	}

	private static void Run()
	{
		GCSettings.LatencyMode = GCLatencyMode.Batch;
		AllocConsole();

		AppDomain.CurrentDomain.UnhandledException += (s, e) =>
		{
			Console.WriteLine($"Unhandled Exception: {e.ExceptionObject}");
		};

		string handleName = $"{Il2CppApi.DllName}.dll";

		while (ModuleHandle == IntPtr.Zero)
		{
			if (GetModuleHandle(handleName) != IntPtr.Zero)
			{
				ModuleHandle = GetModuleHandle(handleName);
				break;
			}

			Console.WriteLine($"Waiting for {handleName} to load...");

			System.Threading.Thread.Sleep(2000);
		}

		Console.WriteLine($"{handleName} loaded at: {ModuleHandle:X}");

		CSharp csharp = new CSharp();
		csharp.GenerateStub();

		DummyDll dummyDll = new DummyDll();
		dummyDll.GenerateAll();
	}

	[DllImport("user32.dll", SetLastError = true)]
	static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

	[UnmanagedCallersOnly(EntryPoint = "DllMain", CallConvs = [typeof(CallConvStdcall)])]
	public static bool DllMain(IntPtr hinstDLL, uint fdwReason, IntPtr lpvReserved)
	{
		switch (fdwReason)
		{
			case 1:
				{
					IntPtr threadHandle = Win32Api.CreateThread(IntPtr.Zero, 0, RunThread, IntPtr.Zero, 0, out _);
					if (threadHandle != IntPtr.Zero)
						Win32Api.CloseHandle(threadHandle);
					break;
				}
		}

		return true;
	}
}