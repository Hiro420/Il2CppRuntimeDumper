using System.Runtime.InteropServices;

namespace Il2CppRuntimeDumper.Il2Cpp;

internal class CustomAttribute
{
	public IntPtr pointer;

	public static unsafe List<CustomAttribute> FromClass(Class cls)
	{
		var list = new List<CustomAttribute>();

		IntPtr info = Il2CppApi.il2cpp_custom_attrs_from_class(cls.pointer);
		if (info == IntPtr.Zero)
			return list;

		try
		{
			IntPtr attrArray = Il2CppApi.il2cpp_custom_attrs_construct(info);
			if (attrArray == IntPtr.Zero)
				return list;

			uint length = Il2CppApi.il2cpp_array_length(attrArray);
			int headerSize = IntPtr.Size * 4; // usually safe for Il2CppArray on 64-bit, but see note below

			for (uint i = 0; i < length; i++)
			{
				IntPtr attrObj = Marshal.ReadIntPtr(attrArray + headerSize + (int)(i * IntPtr.Size));
				if (attrObj == IntPtr.Zero)
					continue;

				list.Add(new CustomAttribute { pointer = attrObj });
			}

			return list;
		}
		finally
		{
			Il2CppApi.il2cpp_custom_attrs_free(info);
		}
	}

	public static unsafe List<CustomAttribute> FromMethod(Method method)
	{
		var list = new List<CustomAttribute>();

		IntPtr info = Il2CppApi.il2cpp_custom_attrs_from_method(method.pointer);
		if (info == IntPtr.Zero)
			return list;

		try
		{
			IntPtr attrArray = Il2CppApi.il2cpp_custom_attrs_construct(info);
			if (attrArray == IntPtr.Zero)
				return list;

			uint length = Il2CppApi.il2cpp_array_length(attrArray);
			int headerSize = IntPtr.Size * 4;

			for (uint i = 0; i < length; i++)
			{
				IntPtr attrObj = Marshal.ReadIntPtr(attrArray + headerSize + (int)(i * IntPtr.Size));
				if (attrObj == IntPtr.Zero)
					continue;

				list.Add(new CustomAttribute { pointer = attrObj });
			}

			return list;
		}
		finally
		{
			Il2CppApi.il2cpp_custom_attrs_free(info);
		}
	}

	public new Type GetType()
	{
		return GetClass().GetType();
	}

	public Class GetClass()
	{
		IntPtr ptr = Il2CppApi.il2cpp_object_get_class(this.pointer);
		return new Class() { pointer = ptr };
	}
}

