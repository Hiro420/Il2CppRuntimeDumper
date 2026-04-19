using System.Reflection;
using System.Runtime.InteropServices;

namespace Il2CppRuntimeDumper.Il2Cpp;

internal unsafe class Property
{
	public IntPtr pointer;

	public string GetName()
	{
		nint namePtr = Il2CppApi.il2cpp_property_get_name(pointer);
		if (namePtr == 0)
			throw new InvalidOperationException("Failed to get name from property.");
		return Marshal.PtrToStringAnsi(namePtr) ?? string.Empty;
	}

	public Class GetDeclaringClass()
	{
		nint classPtr = Il2CppApi.il2cpp_property_get_parent(pointer);
		if (classPtr == 0)
			throw new InvalidOperationException("Failed to get declaring class from property.");
		return new Class { pointer = classPtr };
	}

	public new Type GetType()
	{
		Method targetMethod = GetGetMethod() ?? GetSetMethod() ?? throw new InvalidOperationException("Property does not have a get or set method.");
		return targetMethod.GetReturnType();
	}

	public Method? GetGetMethod()
	{
		nint getMethodPtr = Il2CppApi.il2cpp_property_get_get_method(pointer);
		if (getMethodPtr == 0)
			return null;
		return new Method(getMethodPtr);
	}

	public Method? GetSetMethod()
	{
		nint setMethodPtr = Il2CppApi.il2cpp_property_get_set_method(pointer);
		if (setMethodPtr == 0)
			return null;
		return new Method(setMethodPtr);
	}

	private uint GetFlags()
	{
		return Il2CppApi.il2cpp_property_get_flags(pointer);
	}

	public PropertyAttributes Attributes => (PropertyAttributes)GetFlags();
}
