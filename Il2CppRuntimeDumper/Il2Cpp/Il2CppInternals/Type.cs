using System.Runtime.InteropServices;

namespace Il2CppRuntimeDumper.Il2Cpp;

internal unsafe class Type
{
	public IntPtr pointer;

	public Class GetClass()
	{
		nint classPtr = Il2CppApi.il2cpp_class_from_type(pointer);
		if (classPtr == 0)
			throw new InvalidOperationException("Failed to get class from type.");
		return new Class { pointer = classPtr };
	}

	public string GetName()
	{
		nint namePtr = Il2CppApi.il2cpp_type_get_name(pointer);
		if (namePtr == 0)
			throw new InvalidOperationException("Failed to get name from type.");
		return Marshal.PtrToStringAnsi(namePtr) ?? string.Empty;
	}

	public string GetAssemblyQualifiedName()
	{
		nint aqnPtr = Il2CppApi.il2cpp_type_get_assembly_qualified_name(pointer);
		if (aqnPtr == 0)
			throw new InvalidOperationException("Failed to get assembly qualified name from type.");
		return Marshal.PtrToStringAnsi(aqnPtr) ?? string.Empty;
	}

	public uint GetAttributeFlags()
	{
		return Il2CppApi.il2cpp_type_get_attrs(pointer);
	}

	public int type => Il2CppApi.il2cpp_type_get_type(pointer);
	public bool IsByRef => Il2CppApi.il2cpp_type_is_byref(pointer);
}
