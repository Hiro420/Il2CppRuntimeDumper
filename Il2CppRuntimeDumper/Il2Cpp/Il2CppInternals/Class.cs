using System.Runtime.InteropServices;

namespace Il2CppRuntimeDumper.Il2Cpp;

internal unsafe class Class
{
	public IntPtr pointer;

	public string GetName()
	{
		nint namePtr = Il2CppApi.il2cpp_class_get_name(pointer);
		if (namePtr == 0)
			throw new InvalidOperationException("Failed to get name from class.");
		return Marshal.PtrToStringAnsi(namePtr) ?? string.Empty;
	}

	public string GetNamespace()
	{
		nint namespacePtr = Il2CppApi.il2cpp_class_get_namespace(pointer);
		if (namespacePtr == 0)
			throw new InvalidOperationException("Failed to get namespace from class.");
		return Marshal.PtrToStringAnsi(namespacePtr) ?? string.Empty;
	}

	public Image GetImage()
	{
		nint imagePtr = Il2CppApi.il2cpp_class_get_image(pointer);
		if (imagePtr == 0)
			throw new InvalidOperationException("Failed to get image from class.");
		return new Image { pointer = imagePtr };
	}

	public Class? GetParent()
	{
		nint parentPtr = Il2CppApi.il2cpp_class_get_parent(pointer);
		if (parentPtr == 0)
			return null;
		return new Class { pointer = parentPtr };
	}

	public Class? GetDeclaringType()
	{
		nint declaringTypePtr = Il2CppApi.il2cpp_class_get_declaring_type(pointer);
		if (declaringTypePtr == 0)
			return null;
		return new Class { pointer = declaringTypePtr };
	}

	public Class? GetElementClass()
	{
		nint elementClassPtr = Il2CppApi.il2cpp_class_get_element_class(pointer);
		if (elementClassPtr == 0)
			return null;
		return new Class { pointer = elementClassPtr };
	}

	public new Type GetType()
	{
		nint typePtr = Il2CppApi.il2cpp_class_get_type(pointer);
		if (typePtr == 0)
			throw new InvalidOperationException("Failed to get type from class.");
		return new Type { pointer = typePtr };
	}

	private List<Method> ClassGetMethods()
	{
		var methods = new List<Method>();
		nint iter = 0;
		while (true)
		{
			nint methodPtr = Il2CppApi.il2cpp_class_get_methods(pointer, ref iter);
			if (methodPtr == IntPtr.Zero)
				break;
			methods.Add(new Method(methodPtr));
		}
		return methods;
	}

	private List<Field> ClassGetFields()
	{
		var fields = new List<Field>();
		nint iter = 0;
		while (true)
		{
			nint fieldPtr = Il2CppApi.il2cpp_class_get_fields(pointer, ref iter);
			if (fieldPtr == IntPtr.Zero)
				break;
			fields.Add(new Field { pointer = fieldPtr });
		}
		return fields;
	}

	private List<Class> ClassGetNestedTypes()
	{
		var nestedTypes = new List<Class>();
		nint iter = 0;
		while (true)
		{
			nint nestedTypePtr = Il2CppApi.il2cpp_class_get_nested_types(pointer, ref iter);
			if (nestedTypePtr == IntPtr.Zero)
				break;
			nestedTypes.Add(new Class { pointer = nestedTypePtr });
		}
		return nestedTypes;
	}

	private List<Class> ClassGetInterfaces()
	{
		var interfaces = new List<Class>();
		nint iter = 0;
		while (true)
		{
			nint interfacePtr = Il2CppApi.il2cpp_class_get_interfaces(pointer, ref iter);
			if (interfacePtr == IntPtr.Zero)
				break;
			interfaces.Add(new Class { pointer = interfacePtr });
		}
		return interfaces;
	}

	public List<CustomAttribute> GetCustomAttributes()
	{
		return CustomAttribute.FromClass(this);
	}

	private List<Property> GetProperties()
	{
		var properties = new List<Property>();
		nint iter = 0;
		while (true)
		{
			nint propertyPtr = Il2CppApi.il2cpp_class_get_properties(pointer, ref iter);
			if (propertyPtr == IntPtr.Zero)
				break;
			properties.Add(new Property { pointer = propertyPtr });
		}
		return properties;
	}

	public int GetFlags()
	{
		return Il2CppApi.il2cpp_class_get_flags(pointer);
	}

	public int GetRank()
	{
		return Il2CppApi.il2cpp_class_get_rank(pointer);
	}

	public string GetAssemblyName()
	{
		nint assemblyNamePtr = Il2CppApi.il2cpp_class_get_assemblyname(pointer);
		if (assemblyNamePtr == 0)
			throw new InvalidOperationException("Failed to get assembly name from class.");
		return Marshal.PtrToStringAnsi(assemblyNamePtr) ?? string.Empty;
	}

	public uint GetToken()
	{
		return Il2CppApi.il2cpp_class_get_type_token(pointer);
	}

	public Type? GetEnumBaseType()
	{
		Type enumBaseTypePtr = new Type() { pointer = Il2CppApi.il2cpp_class_enum_basetype(this.pointer) };
		if (enumBaseTypePtr.pointer == 0)
		{
			var fields = ClassGetFields();
			foreach (var field in fields)
			{
				string fieldName = field.GetName();
				if (fieldName == "value__")
				{
					enumBaseTypePtr = field.GetType();
					break;
				}
			}
		}
		if (enumBaseTypePtr.pointer == 0)
			return null;
		return enumBaseTypePtr;
	}


	public List<Class> Interfaces => ClassGetInterfaces();
	public List<Class> NestedTypes => ClassGetNestedTypes();
	public List<Method> Methods => ClassGetMethods();
	public List<Field> Fields => ClassGetFields();
	public List<Property> Properties => GetProperties();
	public bool IsValueType => Il2CppApi.il2cpp_class_is_valuetype(pointer);
	public bool IsEnum => Il2CppApi.il2cpp_class_is_enum(pointer);
	public bool IsGeneric => Il2CppApi.il2cpp_class_is_generic(pointer);
	public bool IsInflated => Il2CppApi.il2cpp_class_is_inflated(pointer);
	public bool IsAbstract => Il2CppApi.il2cpp_class_is_abstract(pointer);
	public bool IsInterface => Il2CppApi.il2cpp_class_is_interface(pointer);
	public bool IsBlittable => Il2CppApi.il2cpp_class_is_blittable(pointer);
}
