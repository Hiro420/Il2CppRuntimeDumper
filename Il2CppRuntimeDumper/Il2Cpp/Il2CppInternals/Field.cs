using System.Reflection;
using System.Runtime.InteropServices;

namespace Il2CppRuntimeDumper.Il2Cpp;

internal unsafe class Field
{
	public IntPtr pointer;

	public string GetName()
	{
		nint namePtr = Il2CppApi.il2cpp_field_get_name(pointer);
		if (namePtr == 0)
			throw new InvalidOperationException("Failed to get name from field.");
		return Marshal.PtrToStringAnsi(namePtr) ?? string.Empty;
	}

	public Class GetParent()
	{
		nint parentPtr = Il2CppApi.il2cpp_field_get_parent(pointer);
		if (parentPtr == 0)
			throw new InvalidOperationException("Failed to get parent class from field.");
		return new Class { pointer = parentPtr };
	}

	public new Type GetType()
	{
		nint typePtr = Il2CppApi.il2cpp_field_get_type(pointer);
		if (typePtr == 0)
			throw new InvalidOperationException("Failed to get type from field.");
		return new Type { pointer = typePtr };
	}

	public uint Offset => Il2CppApi.il2cpp_field_get_offset(pointer);
	public int Flags => Il2CppApi.il2cpp_field_get_flags(pointer);
	public bool IsLiteral => ((FieldAttributes)Flags & FieldAttributes.Literal) == FieldAttributes.Literal;
	public bool IsStatic => ((FieldAttributes)Flags & FieldAttributes.Static) == FieldAttributes.Static;

	public unsafe object? GetStaticValue()
	{
		Type fieldType = GetType();
		Il2CppTypeEnum typeEnum = (Il2CppTypeEnum)fieldType.type;

		if (typeEnum == Il2CppTypeEnum.IL2CPP_TYPE_VAR ||
			typeEnum == Il2CppTypeEnum.IL2CPP_TYPE_MVAR)
		{
			return null;
		}

		if (!IsLiteral)
			return null;

		if (typeEnum == Il2CppTypeEnum.IL2CPP_TYPE_VALUETYPE)
		{
			Class klass = fieldType.GetClass();
			if (klass.IsEnum)
			{
				nint baseTypePtr = Il2CppApi.il2cpp_class_enum_basetype(klass.pointer);
				if (baseTypePtr != 0)
					typeEnum = (Il2CppTypeEnum)Il2CppApi.il2cpp_type_get_type(baseTypePtr);
			}
		}

		switch (typeEnum)
		{
			case Il2CppTypeEnum.IL2CPP_TYPE_BOOLEAN:
				{
					byte value = 0; // bool is typically 1 byte in IL2CPP storage
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value != 0;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_CHAR:
				{
					ushort value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return (char)value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_I1:
				{
					sbyte value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_U1:
				{
					byte value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_I2:
				{
					short value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_U2:
				{
					ushort value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_I4:
				{
					int value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_U4:
				{
					uint value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_I8:
				{
					long value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_U8:
				{
					ulong value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_R4:
				{
					float value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_R8:
				{
					double value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_I:
				{
					nint value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_U:
				{
					nuint value = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &value);
					return value;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_PTR:
			case Il2CppTypeEnum.IL2CPP_TYPE_CLASS:
			case Il2CppTypeEnum.IL2CPP_TYPE_OBJECT:
			case Il2CppTypeEnum.IL2CPP_TYPE_STRING:
			case Il2CppTypeEnum.IL2CPP_TYPE_SZARRAY:
			case Il2CppTypeEnum.IL2CPP_TYPE_ARRAY:
				{
					nint obj = 0;
					Il2CppApi.il2cpp_field_static_get_value(pointer, &obj);

					if (obj == 0)
						return null;

					if (typeEnum == Il2CppTypeEnum.IL2CPP_TYPE_STRING)
					{
						int len = Marshal.ReadInt32(obj + (nint.Size * 2));
						if (len < 0 || len > 1024 * 1024)
							return null;

						return Marshal.PtrToStringUni(obj + (nint.Size * 2) + 4, len);
					}

					return obj;
				}

			default:
				return null;
		}
	}

	public enum Il2CppTypeEnum : int
	{
		Il2CPP_TYPE_END,
		IL2CPP_TYPE_VOID,
		IL2CPP_TYPE_BOOLEAN,
		IL2CPP_TYPE_CHAR,
		IL2CPP_TYPE_I1,
		IL2CPP_TYPE_U1,
		IL2CPP_TYPE_I2,
		IL2CPP_TYPE_U2,
		IL2CPP_TYPE_I4,
		IL2CPP_TYPE_U4,
		IL2CPP_TYPE_I8,
		IL2CPP_TYPE_U8,
		IL2CPP_TYPE_R4,
		IL2CPP_TYPE_R8,
		IL2CPP_TYPE_STRING,
		IL2CPP_TYPE_PTR,
		IL2CPP_TYPE_BYREF,
		IL2CPP_TYPE_VALUETYPE,
		IL2CPP_TYPE_CLASS,
		IL2CPP_TYPE_VAR,
		IL2CPP_TYPE_ARRAY,
		IL2CPP_TYPE_GENERICINST,
		IL2CPP_TYPE_TYPEDBYREF,
		IL2CPP_TYPE_I = 0x18,
		IL2CPP_TYPE_U,
		IL2CPP_TYPE_FNPTR = 0x1b,
		IL2CPP_TYPE_OBJECT,
		IL2CPP_TYPE_SZARRAY,
		IL2CPP_TYPE_MVAR,
		IL2CPP_TYPE_CMOD_REQD,
		IL2CPP_TYPE_CMOD_OPT,
		IL2CPP_TYPE_INTERNAL,

		IL2CPP_TYPE_MODIFIER = 0x40,
		IL2CPP_TYPE_SENTINEL = 0x41,
		IL2CPP_TYPE_PINNED = 0x45,

		IL2CPP_TYPE_ENUM = 0x55,
		IL2CPP_TYPE_IL2CPP_TYPE_INDEX = 0xff
	}
}
