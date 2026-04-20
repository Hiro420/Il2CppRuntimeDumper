using Il2CppRuntimeDumper.Il2Cpp;
using Mono.Cecil;
using Mono.Cecil.Cil;
using CecilCustomAttribute = Mono.Cecil.CustomAttribute;
using CecilFieldAttributes = Mono.Cecil.FieldAttributes;
using CecilMethodAttributes = Mono.Cecil.MethodAttributes;
using CecilPropertyAttributes = Mono.Cecil.PropertyAttributes;
using CecilTypeAttributes = Mono.Cecil.TypeAttributes;
using Il2CppType = Il2CppRuntimeDumper.Il2Cpp.Type;
using Il2CppTypeEnum = Il2CppRuntimeDumper.Il2Cpp.Field.Il2CppTypeEnum;
using SysTypeAttributes = System.Reflection.TypeAttributes;

namespace Il2CppRuntimeDumper.Dumper;

public class DummyDll
{
	private readonly Dictionary<IntPtr, TypeDefinition> _typeDefs = new();
	private readonly Dictionary<IntPtr, AssemblyDefinition> _assemblies = new();
	private readonly Dictionary<IntPtr, ModuleDefinition> _modules = new();
	private readonly Dictionary<string, AssemblyDefinition> _assemblyByName = new();
	private readonly Dictionary<IntPtr, List<Class>> _imageClasses = new();
	private readonly ResolverWithCache asmresolver = new();
	private readonly AssemblyDefinition _il2cppDummyDllAsm = Il2CppDummyDll.Create();
	private readonly Dictionary<ModuleDefinition, MethodReference> _addressAttrCtors = new();
	private readonly Dictionary<ModuleDefinition, MethodReference> _fieldOffsetAttrCtors = new();
	private readonly Dictionary<ModuleDefinition, MethodReference> _tokenAttrCtors = new();
	private TypeSystem typeSystem = null!;

	public void GenerateAll()
	{
		Domain domain = Domain.GetCurrent();
		Il2Cpp.Thread.Attach(domain);

		var assemblies = domain.GetAssemblies();
		typeSystem = _il2cppDummyDllAsm.MainModule.TypeSystem;
		Console.WriteLine($"Start dumping {assemblies.Count} assemblies to DummyDll");

		asmresolver.Register(_il2cppDummyDllAsm);

		foreach (var asm in assemblies)
		{
			Image image = asm.GetImage();
			string imageName = image.GetName();
			string asmName = imageName.EndsWith(".dll") ? imageName[..^4] : imageName;
			ModuleParameters moduleparams = new ModuleParameters { Kind = ModuleKind.Dll, AssemblyResolver = asmresolver };

			var asmDef = AssemblyDefinition.CreateAssembly(
				new AssemblyNameDefinition(asmName, new Version(0, 0, 0, 0)),
				asmName,
				moduleparams
			);

			var mod = asmDef.MainModule;
			mod.AssemblyReferences.Add(new AssemblyNameReference("Il2CppDummyDll", new Version(1, 0, 0, 0)));
			_assemblies[asm.pointer] = asmDef;
			_modules[image.pointer] = mod;
			_assemblyByName[asmName] = asmDef;
			asmresolver.Register(asmDef);
		}

		Console.WriteLine("Generating stubs...");

		foreach (var asm in assemblies)
		{
			Image image = asm.GetImage();
			var classes = image.Classes.Where(c => c.GetName() != "<Module>").ToList(); // annoying dupe
			_imageClasses[image.pointer] = classes;

			foreach (Class cls in classes)
			{
				if (cls.GetDeclaringType() != null)
					continue;
				CreateTypeStub(_modules[image.pointer], cls);
			}
		}

		Console.WriteLine("Populating types...");

		foreach (var asm in assemblies)
		{
			Image image = asm.GetImage();
			var module = _modules[image.pointer];
			foreach (Class cls in _imageClasses[image.pointer])
				PopulateType(module, cls);
		}

		string outputDir = "DummyDll";
		Directory.CreateDirectory(outputDir);

		try
		{
			_il2cppDummyDllAsm.Write(Path.Combine(outputDir, "Il2CppDummyDll.dll"));
		}
		catch (Exception ex)
		{
			Console.WriteLine($"[DummyDll] Failed to write Il2CppDummyDll.dll: {ex.Message}");
		}

		foreach (var asm in assemblies)
		{
			Image image = asm.GetImage();
			string imageName = image.GetName();
			if (!imageName.EndsWith(".dll"))
				imageName += ".dll";
			var asmDef = _assemblies[asm.pointer];

			try
			{
				asmDef.Write(Path.Combine(outputDir, imageName));
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[DummyDll] Failed to write {imageName}: {ex}");
			}
		}

		Console.WriteLine($"[DummyDll] Wrote {assemblies.Count} assemblies to {outputDir}/");
	}

	private void CreateTypeStub(ModuleDefinition module, Class cls)
	{
		string name = cls.GetName();
		string ns = cls.GetNamespace();

		var attrs = ConvertTypeAttributes(cls);
		string baseName = name;
		int genericArity = 0;
		int backtickIdx = name.IndexOf('`');
		if (backtickIdx >= 0)
		{
			baseName = name[..backtickIdx];
			int.TryParse(name[(backtickIdx + 1)..], out genericArity);
		}

		var typeDef = new TypeDefinition(ns, name, attrs);
		_typeDefs[cls.pointer] = typeDef;

		if (genericArity > 0)
		{
			for (int i = 0; i < genericArity; i++)
			{
				string paramName = genericArity == 1 ? "T" : $"T{i}";
				typeDef.GenericParameters.Add(new GenericParameter(paramName, typeDef));
			}
		}

		module.Types.Add(typeDef);

		foreach (Class nested in cls.NestedTypes)
			CreateNestedTypeStub(typeDef, nested);
	}

	private void CreateNestedTypeStub(TypeDefinition parent, Class cls)
	{
		string name = cls.GetName();

		var attrs = ConvertTypeAttributes(cls);
		int genericArity = 0;
		int backtickIdx = name.IndexOf('`');
		if (backtickIdx >= 0 && int.TryParse(name[(backtickIdx + 1)..], out genericArity)) { }

		var typeDef = new TypeDefinition("", name, attrs);
		_typeDefs[cls.pointer] = typeDef;

		if (genericArity > 0)
		{
			for (int i = 0; i < genericArity; i++)
			{
				string paramName = genericArity == 1 ? "T" : $"T{i}";
				typeDef.GenericParameters.Add(new GenericParameter(paramName, typeDef));
			}
		}

		parent.NestedTypes.Add(typeDef);

		foreach (Class nested in cls.NestedTypes)
			CreateNestedTypeStub(typeDef, nested);
	}

	private void PopulateType(ModuleDefinition module, Class cls)
	{
		if (!_typeDefs.TryGetValue(cls.pointer, out var typeDef))
			return;

		try
		{
			SetBaseType(module, cls, typeDef);
			AddInterfaces(module, cls, typeDef);
			AddFields(module, cls, typeDef);
			AddProperties(module, cls, typeDef);
			AddMethods(module, cls, typeDef);
			AddIl2CppAttrs(module, typeDef, cls);
		}
		catch (Exception ex)
		{
			Console.WriteLine($"[DummyDll] Error populating {cls.GetNamespace()}.{cls.GetName()}: {ex}");
		}
	}

	private void SetBaseType(ModuleDefinition module, Class cls, TypeDefinition typeDef)
	{
		if (cls.IsInterface)
			return;

		Class? parent = cls.GetParent();
		if (parent == null)
			return;

		typeDef.BaseType = ResolveTypeReference(module, parent);
	}

	private void AddInterfaces(ModuleDefinition module, Class cls, TypeDefinition typeDef)
	{
		foreach (Class iface in cls.Interfaces)
		{
			var ifaceRef = ResolveTypeReference(module, iface);
			if (ifaceRef != null)
				typeDef.Interfaces.Add(new InterfaceImplementation(ifaceRef));
		}
	}

	private void AddFields(ModuleDefinition module, Class cls, TypeDefinition typeDef)
	{
		if (cls.IsEnum)
		{
			AddEnumFields(module, cls, typeDef);
			return;
		}

		foreach (Field field in cls.Fields)
		{
			string fieldName = field.GetName();
			Il2CppType fieldIl2Type = field.GetType();
			var fieldTypeRef = ResolveIl2CppType(module, fieldIl2Type, typeDef);

			var fieldAttrs = (CecilFieldAttributes)field.Flags;

			var fieldDef = new FieldDefinition(fieldName, fieldAttrs, fieldTypeRef);

			if (field.IsLiteral)
			{
				try
				{
					AddDefaultValue(fieldDef, field);
				}
				catch (Exception ex)
				{
					Console.WriteLine($"[DummyDll] Failed to set default value for {cls.GetNamespace()}.{cls.GetName()}.{fieldName}: {ex}");
				}
			}

			typeDef.Fields.Add(fieldDef);
			AddIl2CppAttrs(module, fieldDef, field);
		}
	}

	private void AddEnumFields(ModuleDefinition module, Class cls, TypeDefinition typeDef)
	{
		Il2CppType? enumBaseType = cls.GetEnumBaseType();
		var underlyingTypeRef = enumBaseType != null
			? ResolveIl2CppType(module, enumBaseType, typeDef) ?? typeSystem.Int32
			: typeSystem.Int32;

		int underlyingCtype = enumBaseType != null ? enumBaseType.type : (int)Il2CppTypeEnum.IL2CPP_TYPE_I4;

		foreach (Field field in cls.Fields)
		{
			string fieldName = field.GetName();
			var fieldAttrs = (CecilFieldAttributes)field.Flags;
			var fieldDef = new FieldDefinition(fieldName, fieldAttrs, underlyingTypeRef);

			if (field.IsLiteral)
			{
				object? constVal = field.GetStaticValue();
				if (constVal != null)
				{
					switch (underlyingCtype)
					{
						case (int)Il2CppTypeEnum.IL2CPP_TYPE_BOOLEAN:
							constVal = Convert.ToInt64(constVal) != 0;
							break;
						case (int)Il2CppTypeEnum.IL2CPP_TYPE_CHAR:
							constVal = unchecked((char)(ushort)Convert.ToInt64(constVal));
							break;
						case (int)Il2CppTypeEnum.IL2CPP_TYPE_I1:
							constVal = unchecked((sbyte)Convert.ToInt64(constVal));
							break;
						case (int)Il2CppTypeEnum.IL2CPP_TYPE_U1:
							constVal = unchecked((byte)Convert.ToInt64(constVal));
							break;
						case (int)Il2CppTypeEnum.IL2CPP_TYPE_I2:
							constVal = unchecked((short)Convert.ToInt64(constVal));
							break;
						case (int)Il2CppTypeEnum.IL2CPP_TYPE_U2:
							constVal = unchecked((ushort)Convert.ToInt64(constVal));
							break;
						case (int)Il2CppTypeEnum.IL2CPP_TYPE_I4:
							constVal = unchecked((int)Convert.ToInt64(constVal));
							break;
						case (int)Il2CppTypeEnum.IL2CPP_TYPE_U4:
							constVal = unchecked((uint)Convert.ToInt64(constVal));
							break;
						case (int)Il2CppTypeEnum.IL2CPP_TYPE_I8:
							constVal = Convert.ToInt64(constVal);
							break;
						case (int)Il2CppTypeEnum.IL2CPP_TYPE_U8:
							constVal = unchecked((ulong)Convert.ToInt64(constVal));
							break;
						default:
							constVal = null;
							break;
					}
					fieldDef.Constant = constVal;
				}
			}

			typeDef.Fields.Add(fieldDef);
			AddIl2CppAttrs(module, fieldDef, field);
		}
	}

	private void AddDefaultValue(FieldDefinition fieldDef, Field field)
	{
		Il2CppType fieldIl2Type = field.GetType();
		object? constVal = field.GetStaticValue();
		if (constVal != null)
		{
			var ctype = fieldIl2Type.type;
			if (ctype == (int)Il2CppTypeEnum.IL2CPP_TYPE_ENUM
				|| ctype == (int)Il2CppTypeEnum.IL2CPP_TYPE_VALUETYPE)
			{
				Class fieldClass = fieldIl2Type.GetClass();
				if (fieldClass.IsEnum)
				{
					nint baseTypePtr = Il2CppApi.il2cpp_class_enum_basetype(fieldClass.pointer);
					if (baseTypePtr != 0)
						ctype = Il2CppApi.il2cpp_type_get_type(baseTypePtr);
				}
			}
			switch (ctype)
			{
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_I:
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_U:
					constVal = null;
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_R4:
					constVal = Convert.ToSingle(constVal);
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_R8:
					constVal = Convert.ToDouble(constVal);
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_BOOLEAN:
					constVal = Convert.ToInt64(constVal) != 0;
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_CHAR:
					constVal = unchecked((char)(ushort)Convert.ToInt64(constVal));
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_I1:
					constVal = unchecked((sbyte)Convert.ToInt64(constVal));
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_U1:
					constVal = unchecked((byte)Convert.ToInt64(constVal));
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_I2:
					constVal = unchecked((short)Convert.ToInt64(constVal));
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_U2:
					constVal = unchecked((ushort)Convert.ToInt64(constVal));
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_I4:
					constVal = unchecked((int)Convert.ToInt64(constVal));
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_U4:
					constVal = unchecked((uint)Convert.ToInt64(constVal));
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_I8:
					constVal = Convert.ToInt64(constVal);
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_U8:
					constVal = unchecked((ulong)Convert.ToUInt64(constVal));
					break;
				case (int)Il2CppTypeEnum.IL2CPP_TYPE_STRING:
					constVal = Convert.ToString(constVal);
					break;
				default:
					constVal = null;
					break;
			}
			fieldDef.Constant = constVal;
		}
	}

	private void AddProperties(ModuleDefinition module, Class cls, TypeDefinition typeDef)
	{
		foreach (Property prop in cls.Properties)
		{
			try
			{
				string propName = prop.GetName();
				Method? getter = prop.GetGetMethod();
				Method? setter = prop.GetSetMethod();
				Method target = getter ?? setter!;

				Il2CppType propIl2Type = target.GetReturnType();
				var propTypeRef = ResolveIl2CppType(module, propIl2Type, typeDef);
				if (propTypeRef == null)
					propTypeRef = typeSystem.Object;

				var propDef = new PropertyDefinition(propName, CecilPropertyAttributes.None, propTypeRef);

				if (getter != null)
				{
					var getterDef = FindOrCreateMethod(module, typeDef, getter);
					if (getterDef != null)
						propDef.GetMethod = getterDef;
				}

				if (setter != null)
				{
					var setterDef = FindOrCreateMethod(module, typeDef, setter);
					if (setterDef != null)
						propDef.SetMethod = setterDef;
				}

				typeDef.Properties.Add(propDef);
			}
			catch { }
		}
	}

	private void AddMethods(ModuleDefinition module, Class cls, TypeDefinition typeDef)
	{
		foreach (Method method in cls.Methods)
		{
			try
			{
				if (FindExistingMethod(typeDef, method) != null)
					continue;

				CreateMethodDef(module, typeDef, method);
			}
			catch { }
		}
	}

	private MethodDefinition? FindOrCreateMethod(ModuleDefinition module, TypeDefinition typeDef, Method il2Method)
	{
		var existing = FindExistingMethod(typeDef, il2Method);
		if (existing != null)
			return existing;
		return CreateMethodDef(module, typeDef, il2Method);
	}

	private MethodDefinition? FindExistingMethod(TypeDefinition typeDef, Method il2Method)
	{
		string name = il2Method.GetName();
		foreach (var m in typeDef.Methods)
		{
			if (m.Name == name && m.Parameters.Count == il2Method.ParamCount)
				return m;
		}
		return null;
	}

	private MethodDefinition? CreateMethodDef(ModuleDefinition module, TypeDefinition typeDef, Method il2Method)
	{
		string methodName = il2Method.GetName();
		var methodAttrs = (CecilMethodAttributes)(int)il2Method.Flags;

		Il2CppType retIl2Type = il2Method.GetReturnType();
		var retTypeRef = ResolveIl2CppType(module, retIl2Type, typeDef) ?? typeSystem.Void;

		var methodDef = new MethodDefinition(methodName, methodAttrs, retTypeRef);
		methodDef.ImplAttributes = (Mono.Cecil.MethodImplAttributes)(int)il2Method.ImplAttributes;

		if (il2Method.IsGeneric && !il2Method.IsInflated)
		{
			string rawName = il2Method.GetName();
			int genCount = (int)il2Method.ParamCount;

			int arity = 0;
			var retName = retIl2Type.GetName();
			arity = CountMethodGenericParams(il2Method);

			if (arity > 0)
			{
				for (int i = 0; i < arity; i++)
				{
					string paramName = arity == 1 ? "T" : $"T{i}";
					if (typeDef.GenericParameters.Any(gp => gp.Name == paramName))
						paramName = $"M{i}";
					methodDef.GenericParameters.Add(new GenericParameter(paramName, methodDef));
				}
			}
		}

		foreach (Parameter param in il2Method.GetParameters())
		{
			var paramTypeRef = ResolveIl2CppType(module, param.Type, typeDef, methodDef);
			if (paramTypeRef == null)
				paramTypeRef = typeSystem.Object;

			methodDef.Parameters.Add(new ParameterDefinition(param.Name, Mono.Cecil.ParameterAttributes.None, paramTypeRef));
		}

		bool noBody = methodAttrs.HasFlag(CecilMethodAttributes.Abstract)
			|| methodDef.ImplAttributes.HasFlag(Mono.Cecil.MethodImplAttributes.InternalCall)
			|| methodDef.ImplAttributes.HasFlag(Mono.Cecil.MethodImplAttributes.Runtime)
			|| methodAttrs.HasFlag(CecilMethodAttributes.PInvokeImpl);

		if (!noBody && retTypeRef != typeSystem.Void)
		{
			methodDef.Body = new MethodBody(methodDef);
			var il = methodDef.Body.GetILProcessor();
			il.Append(il.Create(OpCodes.Ldnull));
			il.Append(il.Create(OpCodes.Throw));
		}
		else if (!noBody)
		{
			methodDef.Body = new MethodBody(methodDef);
			var il = methodDef.Body.GetILProcessor();
			il.Append(il.Create(OpCodes.Ret));
		}

		typeDef.Methods.Add(methodDef);
		AddIl2CppAttrs(module, methodDef, il2Method);
		return methodDef;
	}

	private int CountMethodGenericParams(Method method)
	{
		var seen = new HashSet<string>();
		try
		{
			var retName = method.GetReturnType().GetName();
			CollectMVarNames(retName, seen);
		}
		catch { }

		foreach (var param in method.GetParameters())
		{
			try
			{
				CollectMVarNames(param.Type.GetName(), seen);
			}
			catch { }
		}

		return seen.Count > 0 ? seen.Count : 1;
	}

	private void CollectMVarNames(string typeName, HashSet<string> names)
	{
		if (string.IsNullOrEmpty(typeName))
			return;

		int idx = 0;
		while (idx < typeName.Length)
		{
			int bangIdx = typeName.IndexOf("!!", idx);
			if (bangIdx < 0)
				break;
			int start = bangIdx + 2;
			int end = start;
			while (end < typeName.Length && char.IsLetterOrDigit(typeName[end]))
				end++;
			if (end > start)
				names.Add(typeName[bangIdx..end]);
			idx = end;
		}
	}

	private TypeReference? ResolveTypeReference(ModuleDefinition module, Class cls)
	{
		if (_typeDefs.TryGetValue(cls.pointer, out var existing))
		{
			if (existing.Module == module)
			{
				if (existing.HasGenericParameters)
					return existing;
				return existing;
			}
			return module.ImportReference(existing);
		}

		string name = cls.GetName();
		string ns = cls.GetNamespace();
		return CreateExternalTypeRef(module, cls, ns, name);
	}

	private TypeReference CreateExternalTypeRef(ModuleDefinition module, Class cls, string ns, string name)
	{
		string imageName = "";
		try { imageName = cls.GetImage().GetName(); } catch { }
		string scope = imageName.EndsWith(".dll") ? imageName[..^4] : imageName;

		AssemblyNameReference? scopeRef = null;
		foreach (var r in module.AssemblyReferences)
		{
			if (r.Name == scope) { scopeRef = r; break; }
		}
		if (scopeRef == null)
		{
			scopeRef = new AssemblyNameReference(scope, new Version(0, 0, 0, 0));
			module.AssemblyReferences.Add(scopeRef);
		}

		var typeRef = new TypeReference(ns, name, module, scopeRef);

		int backtickIdx = name.IndexOf('`');
		if (backtickIdx >= 0 && int.TryParse(name[(backtickIdx + 1)..], out int arity))
		{
			for (int i = 0; i < arity; i++)
			{
				string paramName = arity == 1 ? "T" : $"T{i}";
				typeRef.GenericParameters.Add(new GenericParameter(paramName, typeRef));
			}
		}

		return typeRef;
	}

	private TypeReference? ResolveIl2CppType(ModuleDefinition module, Il2CppType il2Type, TypeDefinition? context, MethodDefinition? methodContext = null)
	{
		var typeEnum = (Il2CppTypeEnum)il2Type.type;

		switch (typeEnum)
		{
			case Il2CppTypeEnum.IL2CPP_TYPE_VOID: return typeSystem.Void;
			case Il2CppTypeEnum.IL2CPP_TYPE_BOOLEAN: return typeSystem.Boolean;
			case Il2CppTypeEnum.IL2CPP_TYPE_CHAR: return typeSystem.Char;
			case Il2CppTypeEnum.IL2CPP_TYPE_I1: return typeSystem.SByte;
			case Il2CppTypeEnum.IL2CPP_TYPE_U1: return typeSystem.Byte;
			case Il2CppTypeEnum.IL2CPP_TYPE_I2: return typeSystem.Int16;
			case Il2CppTypeEnum.IL2CPP_TYPE_U2: return typeSystem.UInt16;
			case Il2CppTypeEnum.IL2CPP_TYPE_I4: return typeSystem.Int32;
			case Il2CppTypeEnum.IL2CPP_TYPE_U4: return typeSystem.UInt32;
			case Il2CppTypeEnum.IL2CPP_TYPE_I8: return typeSystem.Int64;
			case Il2CppTypeEnum.IL2CPP_TYPE_U8: return typeSystem.UInt64;
			case Il2CppTypeEnum.IL2CPP_TYPE_R4: return typeSystem.Single;
			case Il2CppTypeEnum.IL2CPP_TYPE_R8: return typeSystem.Double;
			case Il2CppTypeEnum.IL2CPP_TYPE_STRING: return typeSystem.String;
			case Il2CppTypeEnum.IL2CPP_TYPE_OBJECT: return typeSystem.Object;
			case Il2CppTypeEnum.IL2CPP_TYPE_I: return typeSystem.IntPtr;
			case Il2CppTypeEnum.IL2CPP_TYPE_U: return typeSystem.UIntPtr;
			case Il2CppTypeEnum.IL2CPP_TYPE_TYPEDBYREF: return module.ImportReference(typeof(TypedReference));

			case Il2CppTypeEnum.IL2CPP_TYPE_CLASS:
			case Il2CppTypeEnum.IL2CPP_TYPE_VALUETYPE:
				{
					Class cls = il2Type.GetClass();
					var resolved = ResolveTypeReference(module, cls);
					if (il2Type.IsByRef && resolved != null)
						return new ByReferenceType(resolved);
					return resolved;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_PTR:
				{
					var typeName = il2Type.GetName();
					if (typeName.EndsWith("*"))
					{
						string inner = typeName[..^1];
						var innerRef = ResolveTypeNameToCecil(module, inner, context, methodContext);
						if (innerRef != null)
							return new PointerType(innerRef);
					}
					return new PointerType(typeSystem.Void);
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_BYREF:
				{
					var typeName = il2Type.GetName();
					var innerRef = ResolveTypeNameToCecil(module, typeName.TrimEnd('&'), context, methodContext);
					if (innerRef != null)
						return new ByReferenceType(innerRef);
					return new ByReferenceType(typeSystem.Object);
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_SZARRAY:
				{
					Class elemClass = il2Type.GetClass();
					Class? elemInner = elemClass.GetElementClass();
					if (elemInner != null)
					{
						var elemRef = ResolveTypeReference(module, elemInner);
						if (elemRef != null)
							return new ArrayType(elemRef);
					}
					var fallback = ResolveTypeNameToCecil(module, il2Type.GetName(), context, methodContext);
					if (fallback != null)
						return fallback;
					return new ArrayType(typeSystem.Object);
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_ARRAY:
				{
					var typeName = il2Type.GetName();
					var resolved = ResolveTypeNameToCecil(module, typeName, context, methodContext);
					return resolved ?? new ArrayType(typeSystem.Object);
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_GENERICINST:
				{
					var typeName = il2Type.GetName();
					return ResolveTypeNameToCecil(module, typeName, context, methodContext);
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_VAR:
				{
					if (context != null && context.HasGenericParameters)
					{
						var typeName = il2Type.GetName();
						int genIdx = ParseGenericIndex(typeName);
						if (genIdx >= 0 && genIdx < context.GenericParameters.Count)
							return context.GenericParameters[genIdx];
					}
					return typeSystem.Object;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_MVAR:
				{
					if (methodContext != null && methodContext.HasGenericParameters)
					{
						var typeName = il2Type.GetName();
						int genIdx = ParseMVarIndex(typeName);
						if (genIdx >= 0 && genIdx < methodContext.GenericParameters.Count)
							return methodContext.GenericParameters[genIdx];
					}
					return typeSystem.Object;
				}

			case Il2CppTypeEnum.IL2CPP_TYPE_ENUM:
				{
					Class cls = il2Type.GetClass();
					return ResolveTypeReference(module, cls);
				}

			default:
				return typeSystem.Object;
		}
	}

	private TypeReference? ResolveTypeNameToCecil(ModuleDefinition module, string typeName, TypeDefinition? context, MethodDefinition? methodContext)
	{
		if (string.IsNullOrEmpty(typeName))
			return null;

		typeName = typeName.Replace('/', '.');

		if (typeName.EndsWith("*"))
		{
			var inner = ResolveTypeNameToCecil(module, typeName[..^1], context, methodContext);
			return inner != null ? new PointerType(inner) : null;
		}

		if (typeName.EndsWith("&"))
		{
			var inner = ResolveTypeNameToCecil(module, typeName[..^1], context, methodContext);
			return inner != null ? new ByReferenceType(inner) : null;
		}

		if (typeName.EndsWith("[]"))
		{
			var inner = ResolveTypeNameToCecil(module, typeName[..^2], context, methodContext);
			return inner != null ? new ArrayType(inner) : null;
		}

		if (typeName.EndsWith("]") && !typeName.EndsWith("[]"))
		{
			int rank = 1;
			int lastBracket = typeName.LastIndexOf('[');
			if (lastBracket >= 0)
			{
				string bracketContent = typeName[(lastBracket + 1)..^1];
				if (bracketContent.All(c => c == ','))
				{
					rank = bracketContent.Length + 1;
					var inner = ResolveTypeNameToCecil(module, typeName[..lastBracket], context, methodContext);
					return inner != null ? new ArrayType(inner, rank) : null;
				}
			}
		}

		if (typeName.StartsWith("!!"))
		{
			if (methodContext != null && methodContext.HasGenericParameters)
			{
				int idx = ParseMVarIndex(typeName);
				if (idx >= 0 && idx < methodContext.GenericParameters.Count)
					return methodContext.GenericParameters[idx];
			}
			return typeSystem.Object;
		}

		if (typeName.StartsWith("!") && !typeName.StartsWith("!!"))
		{
			if (context != null && context.HasGenericParameters)
			{
				int idx = ParseGenericIndex(typeName);
				if (idx >= 0 && idx < context.GenericParameters.Count)
					return context.GenericParameters[idx];
			}
			return typeSystem.Object;
		}

		if (typeName.Contains('<'))
		{
			int angleIdx = typeName.IndexOf('<');
			string basePart = typeName[..angleIdx];
			string argsPart = typeName[(angleIdx + 1)..^1];

			var args = SplitTopLevel(argsPart);
			string fullBase = basePart + $"`{args.Count}";
			var baseDef = ResolveTypeNameToCecil(module, fullBase, context, methodContext);
			if (baseDef == null)
				return null;

			var git = new GenericInstanceType(baseDef);
			foreach (string arg in args)
			{
				var argRef = ResolveTypeNameToCecil(module, arg.Trim(), context, methodContext);
				git.GenericArguments.Add(argRef ?? typeSystem.Object);
			}
			return git;
		}

		var primitiveRef = ResolvePrimitiveName(module, typeName);
		if (primitiveRef != null)
			return primitiveRef;

		foreach (var td in module.Types)
		{
			string fullName = string.IsNullOrEmpty(td.Namespace) ? td.Name : $"{td.Namespace}.{td.Name}";
			if (fullName == typeName || td.Name == typeName)
				return td;

			var nested = FindNestedType(td, typeName);
			if (nested != null)
				return nested;
		}

		foreach (var kvp in _assemblyByName)
		{
			foreach (var td in kvp.Value.MainModule.Types)
			{
				string fullName = string.IsNullOrEmpty(td.Namespace) ? td.Name : $"{td.Namespace}.{td.Name}";
				if (fullName == typeName || td.Name == typeName)
					return module.ImportReference(td);

				var nested = FindNestedType(td, typeName);
				if (nested != null)
					return module.ImportReference(nested);
			}
		}

		int lastDot = typeName.LastIndexOf('.');
		string resolvedNs = lastDot >= 0 ? typeName[..lastDot] : "";
		string resolvedName = lastDot >= 0 ? typeName[(lastDot + 1)..] : typeName;
		var corlibRef = new TypeReference(resolvedNs, resolvedName, module, typeSystem.CoreLibrary);
		return corlibRef;
	}

	private TypeDefinition? FindNestedType(TypeDefinition parent, string fullName)
	{
		foreach (var nested in parent.NestedTypes)
		{
			string nestedFull = $"{parent.FullName}.{nested.Name}";
			string nestedFull2 = $"{parent.FullName}/{nested.Name}";
			if (nestedFull == fullName || nestedFull2 == fullName || nested.Name == fullName)
				return nested;

			var deeper = FindNestedType(nested, fullName);
			if (deeper != null)
				return deeper;
		}
		return null;
	}

	private TypeReference? ResolvePrimitiveName(ModuleDefinition module, string name)
	{
		return name switch
		{
			"System.Void" or "void" => typeSystem.Void,
			"System.Boolean" or "bool" => typeSystem.Boolean,
			"System.Char" or "char" => typeSystem.Char,
			"System.SByte" or "sbyte" => typeSystem.SByte,
			"System.Byte" or "byte" => typeSystem.Byte,
			"System.Int16" or "short" => typeSystem.Int16,
			"System.UInt16" or "ushort" => typeSystem.UInt16,
			"System.Int32" or "int" => typeSystem.Int32,
			"System.UInt32" or "uint" => typeSystem.UInt32,
			"System.Int64" or "long" => typeSystem.Int64,
			"System.UInt64" or "ulong" => typeSystem.UInt64,
			"System.Single" or "float" => typeSystem.Single,
			"System.Double" or "double" => typeSystem.Double,
			"System.String" or "string" => typeSystem.String,
			"System.Object" or "object" => typeSystem.Object,
			"System.IntPtr" => typeSystem.IntPtr,
			"System.UIntPtr" => typeSystem.UIntPtr,
			"System.TypedReference" => module.ImportReference(typeof(TypedReference)),
			_ => null
		};
	}

	private int ParseGenericIndex(string name)
	{
		string stripped = name.TrimStart('!');
		if (int.TryParse(stripped, out int idx))
			return idx;
		return -1;
	}

	private int ParseMVarIndex(string name)
	{
		if (name.StartsWith("!!"))
		{
			if (int.TryParse(name[2..], out int idx))
				return idx;
		}
		return -1;
	}

	private static List<string> SplitTopLevel(string args)
	{
		var result = new List<string>();
		int depth = 0;
		int start = 0;
		for (int i = 0; i < args.Length; i++)
		{
			char c = args[i];
			if (c == '<' || c == '[') depth++;
			else if (c == '>' || c == ']') depth--;
			else if (c == ',' && depth == 0)
			{
				result.Add(args[start..i]);
				start = i + 1;
			}
		}
		if (start < args.Length)
			result.Add(args[start..]);
		return result;
	}

	private static CecilTypeAttributes ConvertTypeAttributes(Class cls)
	{
		var sysFlags = (SysTypeAttributes)cls.GetFlags();
		var attrs = (CecilTypeAttributes)(int)sysFlags;

		if (cls.GetDeclaringType() != null)
			attrs |= CecilTypeAttributes.NestedPublic;

		return attrs;
	}

	private MethodReference GetAddressAttrCtor(ModuleDefinition module)
	{
		if (!_addressAttrCtors.TryGetValue(module, out var ctor))
		{
			var attrType = _il2cppDummyDllAsm.MainModule.GetType("Il2CppDummyDll", "AddressAttribute");
			ctor = module.ImportReference(attrType.Methods.First(m => m.IsConstructor));
			_addressAttrCtors[module] = ctor;
		}
		return ctor;
	}

	private MethodReference GetFieldOffsetAttrCtor(ModuleDefinition module)
	{
		if (!_fieldOffsetAttrCtors.TryGetValue(module, out var ctor))
		{
			var attrType = _il2cppDummyDllAsm.MainModule.GetType("Il2CppDummyDll", "FieldOffsetAttribute");
			ctor = module.ImportReference(attrType.Methods.First(m => m.IsConstructor));
			_fieldOffsetAttrCtors[module] = ctor;
		}
		return ctor;
	}

	private MethodReference GetTokenAttrCtor(ModuleDefinition module)
	{
		if (!_tokenAttrCtors.TryGetValue(module, out var ctor))
		{
			var attrType = _il2cppDummyDllAsm.MainModule.GetType("Il2CppDummyDll", "TokenAttribute");
			ctor = module.ImportReference(attrType.Methods.First(m => m.IsConstructor));
			_tokenAttrCtors[module] = ctor;
		}
		return ctor;
	}

	private void AddIl2CppAttrs(ModuleDefinition module, TypeDefinition typeDef, Class cls)
	{
		try
		{
			uint token = cls.GetToken();
			if (token != 0)
			{
				var attr = new CecilCustomAttribute(GetTokenAttrCtor(module));
				attr.Fields.Add(new CustomAttributeNamedArgument("Token",
					new CustomAttributeArgument(typeSystem.String, $"0x{token:X}")));
				typeDef.CustomAttributes.Add(attr);
			}
		}
		catch { }
	}

	private void AddIl2CppAttrs(ModuleDefinition module, MethodDefinition methodDef, Method method)
	{
		try
		{
			if (method.RVA == 0x0)
				return;
			var attr = new CecilCustomAttribute(GetAddressAttrCtor(module));
			attr.Fields.Add(new CustomAttributeNamedArgument("RVA",
				new CustomAttributeArgument(typeSystem.String, $"0x{method.RVA:X}")));
			attr.Fields.Add(new CustomAttributeNamedArgument("VA",
				new CustomAttributeArgument(typeSystem.String, $"0x{method.Address:X}")));
			methodDef.CustomAttributes.Add(attr);
		}
		catch { }
	}

	private void AddIl2CppAttrs(ModuleDefinition module, FieldDefinition fieldDef, Field field)
	{
		try
		{
			if (field.Offset == 0x0)
				return;
			var attr = new CecilCustomAttribute(GetFieldOffsetAttrCtor(module));
			attr.Fields.Add(new CustomAttributeNamedArgument("Offset",
				new CustomAttributeArgument(typeSystem.String, $"0x{field.Offset:X}")));
			fieldDef.CustomAttributes.Add(attr);
		}
		catch { }
	}
}

internal class ResolverWithCache : BaseAssemblyResolver
{
	private readonly Dictionary<string, AssemblyDefinition> _cache = new();

	public void Register(AssemblyDefinition asm)
	{
		_cache[asm.Name.Name] = asm;
	}

	public override AssemblyDefinition Resolve(AssemblyNameReference name)
	{
		if (_cache.TryGetValue(name.Name, out var asm))
			return asm;
		return base.Resolve(name);
	}
}
