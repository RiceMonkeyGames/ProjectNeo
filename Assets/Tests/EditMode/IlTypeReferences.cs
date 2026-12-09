using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace ProjectNeo.Tests
{
    /// <summary>
    /// 한 타입이 쓰는 다른 타입을 모은다: 상속·인터페이스·필드·메서드 시그니처와 메서드 본문 IL의 타입·필드·메서드 토큰(TOOL-runtime-layering).
    /// 소스 문자열이 아니라 컴파일된 어셈블리를 읽으므로 using, 전체 이름, 람다 안의 참조를 모두 잡는다.
    /// </summary>
    public static class IlTypeReferences
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.DeclaredOnly;

        static readonly Dictionary<short, OpCode> opCodes = BuildOpCodes();

        static Dictionary<short, OpCode> BuildOpCodes()
        {
            var map = new Dictionary<short, OpCode>();
            foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (field.GetValue(null) is OpCode code) map[code.Value] = code;
            return map;
        }

        /// <summary><paramref name="type"/>이 직접 쓰는 타입들(배열·제네릭 인자는 풀어서)을 <paramref name="into"/>에 더한다.</summary>
        public static void Collect(Type type, HashSet<Type> into)
        {
            Add(type.BaseType, into);
            foreach (Type contract in type.GetInterfaces()) Add(contract, into);
            foreach (FieldInfo field in type.GetFields(All)) Add(field.FieldType, into);
            foreach (ConstructorInfo constructor in type.GetConstructors(All)) CollectMethod(constructor, into);
            foreach (MethodInfo method in type.GetMethods(All))
            {
                Add(method.ReturnType, into);
                CollectMethod(method, into);
            }
        }

        static void CollectMethod(MethodBase method, HashSet<Type> into)
        {
            foreach (ParameterInfo parameter in method.GetParameters()) Add(parameter.ParameterType, into);
            MethodBody body;
            try { body = method.GetMethodBody(); }
            catch (Exception) { return; }
            if (body == null) return;
            foreach (LocalVariableInfo local in body.LocalVariables) Add(local.LocalType, into);
            byte[] il = body.GetILAsByteArray();
            if (il == null) return;
            Type[] typeArgs = method.DeclaringType != null && method.DeclaringType.IsGenericType
                ? method.DeclaringType.GetGenericArguments() : null;
            Type[] methodArgs = method.IsGenericMethod ? method.GetGenericArguments() : null;
            int i = 0;
            while (i < il.Length)
            {
                short value = il[i++];
                if (value == 0xFE && i < il.Length) value = (short)(0xFE00 | il[i++]);
                if (!opCodes.TryGetValue(value, out OpCode code)) return;
                switch (code.OperandType)
                {
                    case OperandType.InlineNone: break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar: i += 1; break;
                    case OperandType.InlineVar: i += 2; break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR: i += 8; break;
                    case OperandType.InlineSwitch: i += 4 + 4 * BitConverter.ToInt32(il, i); break;
                    case OperandType.InlineType:
                    case OperandType.InlineField:
                    case OperandType.InlineMethod:
                    case OperandType.InlineTok:
                        AddToken(method.Module, BitConverter.ToInt32(il, i), typeArgs, methodArgs, into);
                        i += 4;
                        break;
                    default: i += 4; break;
                }
            }
        }

        static void AddToken(Module module, int token, Type[] typeArgs, Type[] methodArgs, HashSet<Type> into)
        {
            MemberInfo member;
            try { member = module.ResolveMember(token, typeArgs, methodArgs); }
            catch (Exception) { return; }
            switch (member)
            {
                case Type type: Add(type, into); break;
                case FieldInfo field: Add(field.DeclaringType, into); Add(field.FieldType, into); break;
                case MethodBase called:
                    Add(called.DeclaringType, into);
                    if (called is MethodInfo info)
                    {
                        Add(info.ReturnType, into);
                        if (info.IsGenericMethod)
                            foreach (Type argument in info.GetGenericArguments()) Add(argument, into);
                    }
                    break;
            }
        }

        static void Add(Type type, HashSet<Type> into)
        {
            while (type != null && (type.IsArray || type.IsByRef || type.IsPointer)) type = type.GetElementType();
            if (type == null || type.IsGenericParameter) return;
            if (type.IsGenericType && !type.IsGenericTypeDefinition)
            {
                foreach (Type argument in type.GetGenericArguments()) Add(argument, into);
                type = type.GetGenericTypeDefinition();
            }
            into.Add(type);
        }
    }
}
