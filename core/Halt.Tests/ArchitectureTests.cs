#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Halt.Content;
using Halt.Core;
using Xunit;

namespace Halt.Tests
{
    /// <summary>
    /// Reads the compiled core and fails when it uses anything that could make two devices
    /// disagree: floating point, clocks, unseeded randomness or hash codes.
    /// </summary>
    public class ArchitectureTests
    {
        private const BindingFlags Everything =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly HashSet<Type> FloatTypes = new HashSet<Type> { typeof(float), typeof(double), typeof(decimal) };

        private static readonly HashSet<string> BannedTypes = new HashSet<string>
        {
            "System.Random", "System.DateTime", "System.DateTimeOffset", "System.Guid", "System.Environment",
            "System.HashCode", "System.Diagnostics.Stopwatch", "System.TimeZoneInfo",
        };

        private static readonly HashSet<OpCode> FloatInstructions = new HashSet<OpCode>
        {
            OpCodes.Ldc_R4, OpCodes.Ldc_R8, OpCodes.Conv_R4, OpCodes.Conv_R8, OpCodes.Conv_R_Un,
        };

        private static readonly Dictionary<short, OpCode> Instructions = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (OpCode)f.GetValue(null)!)
            .ToDictionary(o => o.Value);

        [Theory]
        [InlineData(typeof(Simulation))]
        [InlineData(typeof(ContentLoader))]
        public void Rules_are_deterministic(Type inAssembly)
        {
            var problems = new List<string>();
            foreach (Type type in inAssembly.Assembly.GetTypes())
            {
                Check(type, problems);
            }

            Assert.Empty(problems);
        }

        [Fact]
        public void The_check_itself_catches_bad_code()
        {
            var problems = new List<string>();
            Check(typeof(BadExample), problems);
            Assert.Contains(problems, p => p.Contains("Halves") && p.Contains("floating point"));
            Assert.Contains(problems, p => p.Contains("Rolls") && p.Contains("System.Random"));
            Assert.Contains(problems, p => p.Contains("Hashes") && p.Contains("GetHashCode"));
        }

        [Theory]
        [InlineData(typeof(Simulation))]
        [InlineData(typeof(ContentLoader))]
        public void The_core_needs_nothing_but_the_standard_library(Type inAssembly) =>
            Assert.All(
                inAssembly.Assembly.GetReferencedAssemblies(),
                a => Assert.Contains(a.Name, new[] { "netstandard", "Halt.Core" }));

        private static void Check(Type type, List<string> problems)
        {
            foreach (FieldInfo field in type.GetFields(Everything))
            {
                if (FloatTypes.Contains(field.FieldType))
                {
                    problems.Add(type.Name + "." + field.Name + " stores floating point.");
                }
            }

            foreach (MethodBase method in type.GetMethods(Everything).Cast<MethodBase>().Concat(type.GetConstructors(Everything)))
            {
                string name = type.Name + "." + method.Name;
                IEnumerable<Type> used = method.GetParameters().Select(p => p.ParameterType);
                if (method is MethodInfo info)
                {
                    used = used.Append(info.ReturnType);
                }

                MethodBody? body = method.GetMethodBody();
                if (body != null)
                {
                    used = used.Concat(body.LocalVariables.Select(v => v.LocalType));
                    CheckInstructions(method, name, body.GetILAsByteArray()!, problems);
                }

                if (used.Any(FloatTypes.Contains))
                {
                    problems.Add(name + " uses floating point.");
                }
            }
        }

        private static void CheckInstructions(MethodBase method, string name, byte[] il, List<string> problems)
        {
            int at = 0;
            while (at < il.Length)
            {
                short code = il[at++];
                if (code == 0xFE)
                {
                    code = unchecked((short)(0xFE00 | il[at++]));
                }

                OpCode instruction = Instructions[code];
                if (FloatInstructions.Contains(instruction))
                {
                    problems.Add(name + " uses floating point.");
                }

                if (instruction.OperandType == OperandType.InlineMethod)
                {
                    CheckCall(method, name, BitConverter.ToInt32(il, at), problems);
                }

                at += OperandSize(instruction.OperandType, il, at);
            }
        }

        private static void CheckCall(MethodBase caller, string name, int token, List<string> problems)
        {
            Type[]? typeArguments = caller.DeclaringType!.IsGenericType ? caller.DeclaringType.GetGenericArguments() : null;
            Type[]? methodArguments = caller.IsGenericMethod ? caller.GetGenericArguments() : null;
            MethodBase called = caller.Module.ResolveMethod(token, typeArguments, methodArguments)!;
            string owner = called.DeclaringType?.FullName ?? "";

            // Every compiled iterator asks for its thread id. That is the compiler's own bookkeeping.
            bool iteratorBookkeeping = called.Name == "get_CurrentManagedThreadId" &&
                caller.DeclaringType.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);
            if ((BannedTypes.Contains(owner) && !iteratorBookkeeping) || owner.StartsWith("UnityEngine", StringComparison.Ordinal))
            {
                problems.Add(name + " calls " + owner + ".");
            }

            if (called.Name == nameof(GetHashCode))
            {
                problems.Add(name + " calls GetHashCode, which differs between devices.");
            }
        }

        private static int OperandSize(OperandType type, byte[] il, int at)
        {
            switch (type)
            {
                case OperandType.InlineNone:
                    return 0;
                case OperandType.ShortInlineBrTarget:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar:
                    return 1;
                case OperandType.InlineVar:
                    return 2;
                case OperandType.InlineI8:
                case OperandType.InlineR:
                    return 8;
                case OperandType.InlineSwitch:
                    return 4 + (4 * BitConverter.ToInt32(il, at));
                default:
                    return 4;
            }
        }

        private static class BadExample
        {
            public static int Halves(int value) => (int)(value * 0.5);

            public static int Rolls() => new Random().Next();

            public static int Hashes(string text) => text.GetHashCode();
        }
    }
}
