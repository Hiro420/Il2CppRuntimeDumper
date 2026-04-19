using System.Reflection;
using System.Runtime.InteropServices;

namespace Il2CppRuntimeDumper.Il2Cpp;

internal unsafe class Method
{
	public IntPtr pointer;
	public MethodAttributes Flags;
	public MethodImplAttributes ImplAttributes;

	public Method(IntPtr ptr)
	{
		pointer = ptr;
		GetFlags();
	}

	public string GetName()
	{
		nint namePtr = Il2CppApi.il2cpp_method_get_name(pointer);
		if (namePtr == 0)
			throw new InvalidOperationException("Failed to get name from method.");
		return Marshal.PtrToStringAnsi(namePtr) ?? string.Empty;
	}

	public Class GetDeclaringClass()
	{
		nint classPtr = Il2CppApi.il2cpp_method_get_declaring_type(pointer);
		if (classPtr == 0)
			throw new InvalidOperationException("Failed to get declaring class from method.");
		return new Class { pointer = classPtr };
	}

	public List<Parameter> GetParameters()
	{
		List<Parameter> parameters = new List<Parameter>();
		for (uint i = 0; i < ParamCount; i++)
		{
			nint paramTypePtr = Il2CppApi.il2cpp_method_get_param(pointer, i);
			string paramName = Marshal.PtrToStringAnsi(Il2CppApi.il2cpp_method_get_param_name(pointer, i)) ?? $"param{i}";
			if (paramTypePtr != 0)
			{
				parameters.Add(new Parameter
				(
					type: new Type { pointer = paramTypePtr },
					Name: paramName
				));
			}
		}
		return parameters;
	}

	public Type GetReturnType()
	{
		nint returnTypePtr = Il2CppApi.il2cpp_method_get_return_type(pointer);
		if (returnTypePtr == 0)
			throw new InvalidOperationException("Failed to get return type from method.");
		return new Type { pointer = returnTypePtr };
	}

	public Class GetDeclaringType()
	{
		nint declaringTypePtr = Il2CppApi.il2cpp_method_get_declaring_type(pointer);
		if (declaringTypePtr == 0)
			throw new InvalidOperationException("Failed to get declaring type from method.");
		return new Class { pointer = declaringTypePtr };
	}

	private void GetFlags()
	{
		uint flags = 0u;
		Flags = (MethodAttributes)Il2CppApi.il2cpp_method_get_flags(pointer, ref flags);
		ImplAttributes = (MethodImplAttributes)flags;
	}

	public List<CustomAttribute> GetCustomAttributes()
	{
		return CustomAttribute.FromMethod(this);
	}

	public uint ParamCount => Il2CppApi.il2cpp_method_get_param_count(pointer);
	public bool IsGeneric => Il2CppApi.il2cpp_method_is_generic(pointer);
	public bool IsInflated => Il2CppApi.il2cpp_method_is_inflated(pointer);
	public bool IsInstance => Il2CppApi.il2cpp_method_is_instance(pointer);

	public nint Address => Marshal.ReadIntPtr(pointer);
	public nint RVA => Address != nint.Zero ? Address - Program.ModuleHandle : nint.Zero;
}
