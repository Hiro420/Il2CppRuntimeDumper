using System.Runtime.InteropServices;

namespace Il2CppRuntimeDumper.Il2Cpp;

internal static unsafe class Il2CppApi
{
	public const string DllName = "GameAssembly";

	#region Domain / Assembly

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_domain_get();

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr* il2cpp_domain_get_assemblies(IntPtr domain, ref uint size);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_assembly_get_image(IntPtr assembly);

	#endregion

	#region Class

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_enum_basetype(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_class_is_generic(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_class_is_inflated(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_element_class(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_fields(IntPtr klass, ref IntPtr iter);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_nested_types(IntPtr klass, ref IntPtr iter);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_interfaces(IntPtr klass, ref IntPtr iter);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_properties(IntPtr klass, ref IntPtr iter);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_methods(IntPtr klass, ref IntPtr iter);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_name(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_namespace(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_parent(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_declaring_type(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_class_is_valuetype(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_class_is_blittable(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern int il2cpp_class_get_flags(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_class_is_abstract(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_class_is_interface(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_from_type(IntPtr type);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_type(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint il2cpp_class_get_type_token(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_class_is_enum(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_image(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_class_get_assemblyname(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern int il2cpp_class_get_rank(IntPtr klass);

	#endregion

	#region Field

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern int il2cpp_field_get_flags(IntPtr field);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_field_get_name(IntPtr field);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_field_get_parent(IntPtr field);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint il2cpp_field_get_offset(IntPtr field);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_field_get_type(IntPtr field);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern void il2cpp_field_static_get_value(IntPtr field, void* value);

	#endregion

	#region Method

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_method_get_return_type(IntPtr method);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_method_get_declaring_type(IntPtr method);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_method_get_name(IntPtr method);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_method_is_generic(IntPtr method);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_method_is_inflated(IntPtr method);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_method_is_instance(IntPtr method);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint il2cpp_method_get_param_count(IntPtr method);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_method_get_param(IntPtr method, uint index);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint il2cpp_method_get_flags(IntPtr method, ref uint iflags);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_method_get_param_name(IntPtr method, uint index);

	#endregion

	#region Property

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint il2cpp_property_get_flags(IntPtr prop);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_property_get_get_method(IntPtr prop);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_property_get_set_method(IntPtr prop);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_property_get_name(IntPtr prop);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_property_get_parent(IntPtr prop);

	#endregion

	#region Object / Thread

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_object_get_class(IntPtr obj);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_thread_attach(IntPtr domain);

	#endregion

	#region Type

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern int il2cpp_type_get_type(IntPtr type);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_type_get_name(IntPtr type);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern bool il2cpp_type_is_byref(IntPtr type);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint il2cpp_type_get_attrs(IntPtr type);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_type_get_assembly_qualified_name(IntPtr type);

	#endregion

	#region Image

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_image_get_assembly(IntPtr image);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_image_get_name(IntPtr image);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_image_get_filename(IntPtr image);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint il2cpp_image_get_class_count(IntPtr image);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_image_get_class(IntPtr image, uint index);

	#endregion

	#region Custom Attributes

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_custom_attrs_from_class(IntPtr klass);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_custom_attrs_from_method(IntPtr method);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr il2cpp_custom_attrs_construct(IntPtr cinfo);

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern void il2cpp_custom_attrs_free(IntPtr ainfo);

	#endregion

	#region Array

	[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint il2cpp_array_length(IntPtr array);

	#endregion
}