using System.Runtime.InteropServices;

namespace Il2CppRuntimeDumper.Il2Cpp;

internal class Image
{
	public IntPtr pointer;

	public Assembly GetAssembly()
	{
		nint assemblyPtr = Il2CppApi.il2cpp_image_get_assembly(pointer);
		if (assemblyPtr == 0)
			throw new InvalidOperationException("Failed to get assembly from image.");
		return new Assembly { pointer = assemblyPtr };
	}

	public string GetName()
	{
		nint namePtr = Il2CppApi.il2cpp_image_get_name(pointer);
		if (namePtr == 0)
			throw new InvalidOperationException("Failed to get name from image.");
		return Marshal.PtrToStringAnsi(namePtr) ?? string.Empty;
	}

	public string GetFilename()
	{
		nint filenamePtr = Il2CppApi.il2cpp_image_get_filename(pointer);
		if (filenamePtr == 0)
			throw new InvalidOperationException("Failed to get filename from image.");
		return Marshal.PtrToStringAnsi(filenamePtr) ?? string.Empty;
	}

	public uint GetClassCount()
	{
		return Il2CppApi.il2cpp_image_get_class_count(pointer);
	}

	private List<Class> GetClasses()
	{
		List<Class> classes = new List<Class>();
		for (uint i = 0; i < ClassCount; i++)
		{
			nint classPtr = Il2CppApi.il2cpp_image_get_class(pointer, i);
			if (classPtr != 0)
				classes.Add(new Class { pointer = classPtr });
		}
		return classes;
	}

	public List<Class> Classes => GetClasses();
	public uint ClassCount => GetClassCount();
}
