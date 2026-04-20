using Mono.Cecil;
using Mono.Cecil.Cil;
using CecilFieldAttributes = Mono.Cecil.FieldAttributes;
using CecilMethodAttributes = Mono.Cecil.MethodAttributes;
using CecilTypeAttributes = Mono.Cecil.TypeAttributes;

namespace Il2CppRuntimeDumper.Dumper;

public static class Il2CppDummyDll
{
	private const string AssemblyName = "Il2CppDummyDll";
	private const string ModuleName = "Il2CppDummyDll.dll";
	private const string NamespaceName = "Il2CppDummyDll";

	public static AssemblyDefinition Create()
	{
		var assembly = AssemblyDefinition.CreateAssembly(
			new AssemblyNameDefinition(AssemblyName, new Version(1, 0, 0, 0)),
			ModuleName,
			ModuleKind.Dll);

		var module = assembly.MainModule;
		var stringType = module.TypeSystem.String;
		var attributeBaseType = module.ImportReference(typeof(Attribute));

		module.Types.Add(CreateAttributeType(
			module,
			attributeBaseType,
			"AddressAttribute",
			("RVA", stringType),
			("Offset", stringType),
			("VA", stringType),
			("Slot", stringType)));

		module.Types.Add(CreateAttributeType(
			module,
			attributeBaseType,
			"FieldOffsetAttribute",
			("Offset", stringType)));

		module.Types.Add(CreateAttributeType(
			module,
			attributeBaseType,
			"TokenAttribute",
			("Token", stringType)));

		return assembly;
	}

	private static TypeDefinition CreateAttributeType(
		ModuleDefinition module,
		TypeReference baseType,
		string name,
		params (string Name, TypeReference Type)[] fields)
	{
		var type = new TypeDefinition(
			NamespaceName,
			name,
			CecilTypeAttributes.Class |
			CecilTypeAttributes.Public |
			CecilTypeAttributes.BeforeFieldInit,
			baseType);

		foreach (var (fieldName, fieldType) in fields)
		{
			type.Fields.Add(new FieldDefinition(
				fieldName,
				CecilFieldAttributes.Public,
				fieldType));
		}

		type.Methods.Add(CreateDefaultConstructor(module));
		return type;
	}

	private static MethodDefinition CreateDefaultConstructor(ModuleDefinition module)
	{
		var ctor = new MethodDefinition(
			".ctor",
			CecilMethodAttributes.Public |
			CecilMethodAttributes.HideBySig |
			CecilMethodAttributes.SpecialName |
			CecilMethodAttributes.RTSpecialName,
			module.TypeSystem.Void);

		var objectCtor = new MethodReference(
			".ctor",
			module.TypeSystem.Void,
			module.ImportReference(typeof(Attribute)))
		{
			HasThis = true
		};

		var il = ctor.Body.GetILProcessor();
		il.Emit(OpCodes.Ldarg_0);
		il.Emit(OpCodes.Call, objectCtor);
		il.Emit(OpCodes.Ret);

		return ctor;
	}
}