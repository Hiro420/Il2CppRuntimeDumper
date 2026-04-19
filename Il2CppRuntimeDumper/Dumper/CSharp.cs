using Il2CppRuntimeDumper.Il2Cpp;
using System.Text;
using FieldAttributes = System.Reflection.FieldAttributes;
using MethodAttributes = System.Reflection.MethodAttributes;
using TypeAttributes = System.Reflection.TypeAttributes;

namespace Il2CppRuntimeDumper.Dumper;

public class CSharp
{
	public StringBuilder _sb = new StringBuilder();
	public uint TypeDefIndex = 0;

	private static readonly Dictionary<string, string> BuiltInTypeMap = new()
	{
		{ "System.Void", "void" },
		{ "System.Boolean", "bool" },
		{ "System.Byte", "byte" },
		{ "System.SByte", "sbyte" },
		{ "System.Int16", "short" },
		{ "System.UInt16", "ushort" },
		{ "System.Int32", "int" },
		{ "System.UInt32", "uint" },
		{ "System.Int64", "long" },
		{ "System.UInt64", "ulong" },
		{ "System.Single", "float" },
		{ "System.Double", "double" },
		{ "System.Decimal", "decimal" },
		{ "System.Char", "char" },
		{ "System.String", "string" },
		{ "System.Object", "object" },
	};

	public void GenerateStub()
	{
		Domain domain = Domain.GetCurrent();
		Il2Cpp.Thread.Attach(domain);
		Dictionary<Assembly, Image> assemblyImageMap = domain.GetAssemblies().ToDictionary(assembly => assembly, assembly => assembly.GetImage());
		Console.WriteLine($"Found {assemblyImageMap.Count} assemblies.");
		foreach (KeyValuePair<Assembly, Image> kvp in assemblyImageMap)
		{
			Assembly assembly = kvp.Key;
			Image image = kvp.Value;
			_sb.AppendLine($"// Image: {image.GetName()} - {image.ClassCount}");
		}
		_sb.AppendLine();
		foreach (Image image in assemblyImageMap.Values)
		{
			Console.WriteLine($"Processing image: {image.GetName()} with {image.ClassCount} classes.");
			foreach (Class @class in image.Classes)
			{
				OutputClass(@class);
			}
		}
		Console.WriteLine("Dumping to dump.cs...");
		using (StreamWriter writer = new StreamWriter($"dump.cs"))
		{
			writer.Write(_sb.ToString());
		}
	}

	private void OutputClass(Class @class)
	{
		string contextNamespace = @class.GetNamespace();

		Class? declaring = @class.GetDeclaringType();
		if (declaring != null)
		{
			Class outermost = declaring;
			while (outermost.GetDeclaringType() != null)
				outermost = outermost.GetDeclaringType()!;
			contextNamespace = outermost.GetNamespace();
		}

		string classModifiers = GetClassModifiers(@class);
		string className = ResolveClassName(@class);
		string classKind = GetClassKind(@class);

		_sb.AppendLine($"// Namespace: {contextNamespace}");

		List<string> baseList = [];

		if (!@class.IsEnum && !@class.IsValueType && !@class.IsInterface)
		{
			Class? parent = @class.GetParent();
			if (parent != null)
			{
				string parentRef = GetResolvedClassRef(parent, contextNamespace);
				if (parentRef != "object")
					baseList.Add(parentRef);
			}
		}

		foreach (Class iface in @class.Interfaces)
			baseList.Add(GetResolvedClassRef(iface, contextNamespace));

		string inheritanceStr = baseList.Count > 0 ? $" : {string.Join(", ", baseList)}" : "";

		foreach (CustomAttribute attr in @class.GetCustomAttributes())
			OutputCustomAttribute(attr, contextNamespace);

		_sb.AppendLine($"{classModifiers} {classKind} {className}{inheritanceStr} // TypeDefIndex: {TypeDefIndex++}");
		_sb.AppendLine("{");

		List<Method> methods = @class.Methods;
		List<Field> fields = @class.Fields;
		List<Property> properties = @class.Properties;

		if (fields.Count > 0)
		{
			_sb.AppendLine("\t// Fields");
			foreach (Field field in fields)
				OutputField(field, contextNamespace);
		}
		if (properties.Count > 0)
		{
			if (fields.Count > 0)
				_sb.AppendLine();
			_sb.AppendLine("\t// Properties");
			foreach (var prop in properties)
			{
				OutputProperty(prop, contextNamespace);
			}
		}
		if (methods.Count > 0)
		{
			if (fields.Count > 0 || properties.Count > 0)
				_sb.AppendLine();
			_sb.AppendLine("\t// Methods");
			for (int i = 0; i < methods.Count; i++)
			{
				_sb.AppendLine();
				OutputMethod(methods[i], contextNamespace);
			}
		}
		_sb.AppendLine("}");
		_sb.AppendLine();
	}

	private void OutputCustomAttribute(CustomAttribute attribute, string contextNamespace, bool indent = false)
	{
		string attrType = ResolveTypeName(attribute.GetType().GetName(), contextNamespace, out _);
		string attrName = attrType.EndsWith("Attribute") ? attrType[..^9] : attrType;
		string indentStr = indent ? "\t" : "";
		_sb.AppendLine($"{indentStr}[{attrName}]");
	}

	private void OutputProperty(Property property, string contextNamespace)
	{
		string propertyType = ResolveTypeName(property.GetType().GetName(), contextNamespace, out bool needsUnsafe);
		string propertyName = property.GetName();
		Method? getMethod = property.GetGetMethod();
		Method? setMethod = property.GetSetMethod();
		string methodModifiers = GetMethodModifiers(getMethod ?? setMethod!);
		if (needsUnsafe) methodModifiers += " unsafe";
		var accessors = new List<string>(2);
		if (getMethod != null) accessors.Add("get;");
		if (setMethod != null) accessors.Add("set;");

		string accessorStr = string.Join(" ", accessors);

		string comment = (getMethod, setMethod) switch
		{
			(not null, not null) => $" // getter {getMethod.GetName()}, setter {setMethod.GetName()}",
			(not null, null) => $" // getter {getMethod.GetName()}",
			(null, not null) => $" // setter {setMethod.GetName()}",
			_ => string.Empty
		};

		_sb.AppendLine($"\t{methodModifiers} {propertyType} {propertyName} {{ {accessorStr} }}{comment}");
	}

	private void OutputMethod(Method method, string contextNamespace)
	{
		string methodModifiers = GetMethodModifiers(method);
		string returnType = ResolveTypeName(method.GetReturnType().GetName(), contextNamespace, out bool returnUnsafe);
		string methodName = method.GetName();

		bool needsUnsafe = returnUnsafe;

		var paramStrings = new List<string>();
		foreach (Parameter p in method.GetParameters())
		{
			string paramType = ResolveTypeName(p.Type.GetName(), contextNamespace, out bool paramUnsafe);
			if (paramUnsafe) needsUnsafe = true;
			paramStrings.Add($"{paramType} {p.Name}");
		}

		string parameters = string.Join(", ", paramStrings);
		string unsafeStr = needsUnsafe ? " unsafe" : "";

		_sb.AppendLine($"\t// RVA: 0x{method.RVA:X} VA: 0x{method.Address:X}");
		foreach (CustomAttribute attr in method.GetCustomAttributes())
			OutputCustomAttribute(attr, contextNamespace, true);
		_sb.AppendLine($"\t{methodModifiers}{unsafeStr} {returnType} {methodName}({parameters}) {{ }}");
	}

	private void OutputField(Field field, string contextNamespace)
	{
		string fieldModifiers = GetFieldModifiers(field);
		string fieldType = ResolveTypeName(field.GetType().GetName(), contextNamespace, out bool needsUnsafe);
		string fieldName = field.GetName();

		if (field.IsLiteral && !needsUnsafe)
			fieldModifiers += " const";

		string unsafeStr = needsUnsafe ? " unsafe" : "";

		_sb.Append($"\t{fieldModifiers}{unsafeStr} {fieldType} {fieldName}");

		if (field.IsLiteral)
		{
			try
			{
				object? value = field.GetStaticValue();
				if (value != null)
					_sb.Append($" = {FormatConstant(value)}");
			}
			catch { }
		}

		_sb.Append(";");

		uint offset = field.Offset;
		if (offset != 0)
			_sb.Append($" // 0x{offset:X}");

		_sb.AppendLine();
	}

	private static string FormatConstant(object value)
	{
		return value switch
		{
			bool b => b ? "true" : "false",
			string s => $"\"{EscapeString(s)}\"",
			char c => $"'{EscapeChar(c)}'",
			float f => f.ToString("R") + "f",
			double d => d.ToString("R"),
			long l => l.ToString() + "L",
			ulong ul => ul.ToString() + "UL",
			uint ui => ui.ToString() + "U",
			_ => value.ToString() ?? "0",
		};
	}

	private static string EscapeString(string s)
	{
		var sb = new StringBuilder(s.Length);
		foreach (char c in s)
			sb.Append(EscapeChar(c));
		return sb.ToString();
	}

	private static string EscapeChar(char c) => c switch
	{
		'\'' => "\\'",
		'\\' => "\\\\",
		'\0' => "\\0",
		'\n' => "\\n",
		'\r' => "\\r",
		'\t' => "\\t",
		_ when char.IsControl(c) => $"\\u{(int)c:X4}",
		_ => c.ToString(),
	};

	private string ResolveTypeName(string rawName, string contextNamespace, out bool needsUnsafe)
	{
		needsUnsafe = false;
		if (string.IsNullOrEmpty(rawName))
			return rawName;
		return ResolveTypeCore(rawName.Replace('/', '.'), contextNamespace, ref needsUnsafe);
	}

	private string ResolveTypeCore(string name, string contextNamespace, ref bool needsUnsafe)
	{
		name = name.Trim();

		if (name.EndsWith('*'))
		{
			needsUnsafe = true;
			return ResolveTypeCore(name[..^1], contextNamespace, ref needsUnsafe) + "*";
		}

		if (name.EndsWith('&'))
			return "ref " + ResolveTypeCore(name[..^1], contextNamespace, ref needsUnsafe);

		if (name.EndsWith(']'))
		{
			int open = FindMatchingBracket(name, '[', ']');
			if (open >= 0)
			{
				string inside = name[(open + 1)..^1];
				if (inside.Length == 0 || inside.All(c => c == ','))
					return ResolveTypeCore(name[..open], contextNamespace, ref needsUnsafe) + name[open..];
			}
		}

		if (name.EndsWith('>'))
		{
			int open = FindMatchingBracket(name, '<', '>');
			if (open >= 0)
			{
				string baseName = name[..open];
				string argsStr = name[(open + 1)..^1];

				int bt = baseName.IndexOf('`');
				if (bt >= 0) baseName = baseName[..bt];

				baseName = ResolveSimpleName(baseName, contextNamespace);
				var args = SplitTopLevel(argsStr, ',');
				var resolved = new List<string>();
				foreach (var a in args)
					resolved.Add(ResolveTypeCore(a.Trim(), contextNamespace, ref needsUnsafe));
				return $"{baseName}<{string.Join(", ", resolved)}>";
			}
		}

		int backtick = name.IndexOf('`');
		if (backtick >= 0)
		{
			int bracket = name.IndexOf('[', backtick);
			if (bracket >= 0 && name.EndsWith(']'))
			{
				string baseName = name[..backtick];
				string argsStr = name[(bracket + 1)..^1];

				baseName = ResolveSimpleName(baseName, contextNamespace);
				var args = SplitTopLevel(argsStr, ',');
				var resolved = new List<string>();
				foreach (var a in args)
					resolved.Add(ResolveTypeCore(a.Trim(), contextNamespace, ref needsUnsafe));
				return $"{baseName}<{string.Join(", ", resolved)}>";
			}

			string baseOpen = name[..backtick];
			string arityStr = name[(backtick + 1)..];
			baseOpen = ResolveSimpleName(baseOpen, contextNamespace);
			if (int.TryParse(arityStr, out int arity) && arity > 0)
			{
				string typeParams = arity == 1 ? "T" : string.Join(", ", Enumerable.Range(1, arity).Select(i => $"T{i}"));
				return $"{baseOpen}<{typeParams}>";
			}
			return baseOpen;
		}

		return ResolveSimpleName(name, contextNamespace);
	}

	private string ResolveSimpleName(string name, string contextNamespace)
	{
		if (BuiltInTypeMap.TryGetValue(name, out var alias))
			return alias;

		if (!string.IsNullOrEmpty(contextNamespace) && name.StartsWith(contextNamespace + "."))
			return name[(contextNamespace.Length + 1)..];

		return name;
	}

	private string ResolveClassName(Class @class)
	{
		string name = @class.GetName();
		int backtick = name.IndexOf('`');
		if (backtick >= 0)
		{
			string arityStr = name[(backtick + 1)..];
			name = name[..backtick];
			if (int.TryParse(arityStr, out int arity) && arity > 0)
			{
				string typeParams = arity == 1 ? "T" : string.Join(", ", Enumerable.Range(1, arity).Select(i => $"T{i}"));
				name += $"<{typeParams}>";
			}
		}
		return name;
	}

	private string GetResolvedClassRef(Class @class, string contextNamespace)
	{
		string typeName = @class.GetType().GetName();
		return ResolveTypeName(typeName, contextNamespace, out _);
	}

	private static int FindMatchingBracket(string s, char open, char close)
	{
		int depth = 0;
		for (int i = s.Length - 1; i >= 0; i--)
		{
			if (s[i] == close) depth++;
			else if (s[i] == open) { depth--; if (depth == 0) return i; }
		}
		return -1;
	}

	private static List<string> SplitTopLevel(string s, char separator)
	{
		var result = new List<string>();
		int depth = 0;
		int start = 0;
		for (int i = 0; i < s.Length; i++)
		{
			char c = s[i];
			if (c == '<' || c == '[') depth++;
			else if (c == '>' || c == ']') depth--;
			else if (c == separator && depth == 0)
			{
				result.Add(s[start..i]);
				start = i + 1;
			}
		}
		result.Add(s[start..]);
		return result;
	}

	private string GetClassKind(Class @class)
	{
		if (@class.IsEnum) return "enum";
		if (@class.IsInterface) return "interface";
		if (@class.IsValueType) return "struct";
		return "class";
	}

	private string GetMethodModifiers(Method method)
	{
		MethodAttributes flags = method.Flags;
		MethodAttributes access = flags & MethodAttributes.MemberAccessMask;
		List<string> modifiers = [];

		switch (access)
		{
			case MethodAttributes.Public:
				modifiers.Add("public");
				break;
			case MethodAttributes.Private:
				modifiers.Add("private");
				break;
			case MethodAttributes.Family:
				modifiers.Add("protected");
				break;
			case MethodAttributes.Assembly:
				modifiers.Add("internal");
				break;
			case MethodAttributes.FamORAssem:
				modifiers.Add("protected internal");
				break;
			case MethodAttributes.FamANDAssem:
				modifiers.Add("private protected");
				break;
		}

		if ((flags & MethodAttributes.Static) != 0)
			modifiers.Add("static");
		if ((flags & MethodAttributes.Abstract) != 0)
			modifiers.Add("abstract");
		else if ((flags & MethodAttributes.Virtual) != 0 && (flags & MethodAttributes.NewSlot) == 0)
			modifiers.Add("override");
		else if ((flags & MethodAttributes.Virtual) != 0)
			modifiers.Add("virtual");

		return string.Join(" ", modifiers);
	}

	private string GetFieldModifiers(Field field)
	{
		FieldAttributes flags = (FieldAttributes)field.Flags;
		FieldAttributes access = flags & FieldAttributes.FieldAccessMask;
		List<string> modifiers = [];

		switch (access)
		{
			case FieldAttributes.Public:
				modifiers.Add("public");
				break;
			case FieldAttributes.Private:
				modifiers.Add("private");
				break;
			case FieldAttributes.Family:
				modifiers.Add("protected");
				break;
			case FieldAttributes.Assembly:
				modifiers.Add("internal");
				break;
			case FieldAttributes.FamORAssem:
				modifiers.Add("protected internal");
				break;
			case FieldAttributes.FamANDAssem:
				modifiers.Add("private protected");
				break;
		}

		if ((flags & FieldAttributes.Static) != 0 && !field.IsLiteral)
			modifiers.Add("static");
		if ((flags & FieldAttributes.InitOnly) != 0)
			modifiers.Add("readonly");

		return string.Join(" ", modifiers);
	}

	private string GetClassModifiers(Class @class)
	{
		TypeAttributes flags = (TypeAttributes)@class.GetFlags();
		List<string> modifiers = [];

		switch (flags & TypeAttributes.VisibilityMask)
		{
			case TypeAttributes.Public:
			case TypeAttributes.NestedPublic:
				modifiers.Add("public");
				break;

			case TypeAttributes.NotPublic:
				modifiers.Add("internal");
				break;

			case TypeAttributes.NestedPrivate:
				modifiers.Add("private");
				break;

			case TypeAttributes.NestedFamily:
				modifiers.Add("protected");
				break;

			case TypeAttributes.NestedAssembly:
				modifiers.Add("internal");
				break;

			case TypeAttributes.NestedFamORAssem:
				modifiers.Add("protected internal");
				break;

			case TypeAttributes.NestedFamANDAssem:
				modifiers.Add("private protected");
				break;
		}

		bool isAbstract = (flags & TypeAttributes.Abstract) != 0;
		bool isSealed = (flags & TypeAttributes.Sealed) != 0;

		if (isAbstract && isSealed)
		{
			modifiers.Add("static");
		}
		else
		{
			if (isAbstract && !@class.IsInterface)
				modifiers.Add("abstract");

			if (isSealed && !@class.IsValueType && !@class.IsEnum)
				modifiers.Add("sealed");
		}

		return string.Join(" ", modifiers);
	}
}
