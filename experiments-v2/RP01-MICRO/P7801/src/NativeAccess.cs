// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The narrow native adapter of experiment P78-PRIMARY-01, subcase P78.1.
//
// Why it is needed, in human terms. The standard chain of admission to preference
// training consists of real product steps, but part of them
// is declared visible only to "friend" assemblies. A separate isolated host
// of the experiment is not on this list and must not be on it.
//
// This file does NOT change a single line of the product, does NOT switch off a single
// guard and does NOT replace a single formula. It only calls real
// product members by their exact names. If there is no exact member, the adapter
// names the missing capability completely, the assembly, the type, the name of the member, and
// the experiment stops with a nonzero exit code.

using System.Reflection;

namespace P7801Experiment;

/// <summary>Exactly the named product member of the regular admission chain is missing.</summary>
internal sealed class MissingNativeCapabilityException : Exception
{
    /// <summary>Creates a refusal with a full human and machine description of the gap.</summary>
    public MissingNativeCapabilityException(string assembly, string type, string member, string detail)
        : base($"P7801_MISSING_NATIVE_CAPABILITY: сборка {assembly}, тип {type}, член {member}. {detail}")
    {
        AssemblyName = assembly; // Which product assembly was checked.
        TypeName = type; // Which product type was checked.
        MemberName = member; // Which exact member was not found or did not fit.
        Detail = detail; // A human explanation of what exactly did not match.
    }

    public string AssemblyName { get; } // The assembly of the missing capability.
    public string TypeName { get; } // The type of the missing capability.
    public string MemberName { get; } // The member of the missing capability.
    public string Detail { get; } // The explanation for the report.
}

/// <summary>Access to the real product members of the regular chain without changing the product.</summary>
internal static class NativeAccess
{
    // All the accesses are recorded: the report must show what exactly was called.
    private static readonly List<string> Reached = [];

    /// <summary>The list of the product members actually reached, for the evidence file.</summary>
    public static IReadOnlyList<string> ReachedMembers => Reached;

    /// <summary>Finds a product type by the assembly and the full name; otherwise gives an exact refusal.</summary>
    public static Type Type(Assembly assembly, string fullName)
        => assembly.GetType(fullName, throwOnError: false, ignoreCase: false)
            ?? throw new MissingNativeCapabilityException(assembly.GetName().Name ?? "?", fullName, "<тип>",
                "тип не найден в фактически загруженной продуктовой сборке");

    /// <summary>Finds a method by the name and the number of parameters; otherwise gives an exact refusal.</summary>
    public static MethodInfo Method(Type type, string name, int parameterCount, bool isStatic)
    {
        var flags = BindingFlags.Public | BindingFlags.NonPublic
            | (isStatic ? BindingFlags.Static : BindingFlags.Instance); // Internal members are visible to reflection too.
        var candidates = type.GetMethods(flags)
            .Where(method => method.Name == name && method.GetParameters().Length == parameterCount)
            .ToArray(); // All the overloads with the needed number of parameters.
        if (candidates.Length != 1)
        {
            throw new MissingNativeCapabilityException(type.Assembly.GetName().Name ?? "?", type.FullName ?? type.Name,
                name, $"ожидалась ровно одна перегрузка с {parameterCount} параметрами, найдено {candidates.Length}");
        }

        Remember($"{type.FullName}.{name}/{parameterCount}"); // The member is reached: a record for the evidence.
        return candidates[0]; // The only fitting overload.
    }

    /// <summary>Calls a product method and unwraps the original exception without hiding it.</summary>
    public static object? Invoke(MethodInfo method, object? instance, params object?[] arguments)
    {
        try
        {
            return method.Invoke(instance, arguments); // The real product call.
        }
        catch (TargetInvocationException wrapper) when (wrapper.InnerException is not null)
        {
            throw wrapper.InnerException; // The product refusal is shown as it is, without a substitution.
        }
    }

    /// <summary>Builds a delegate of the kind the product needs from a product method of the same kind.</summary>
    public static Delegate DelegateFor(Type delegateType, object instance, string methodName)
    {
        var invoke = delegateType.GetMethod("Invoke")
            ?? throw new MissingNativeCapabilityException("System", delegateType.FullName ?? "?", "Invoke",
                "тип делегата не имеет метода Invoke");
        var wanted = invoke.GetParameters().Select(parameter => parameter.ParameterType).ToArray(); // The required parameter types.
        var type = instance.GetType(); // The actual product type of the method's source.
        var candidates = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Where(method => method.Name == methodName
                && method.ReturnType == invoke.ReturnType
                && method.GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(wanted))
            .ToArray(); // Exactly the same kind that the product expects.
        if (candidates.Length != 1)
        {
            throw new MissingNativeCapabilityException(type.Assembly.GetName().Name ?? "?", type.FullName ?? type.Name,
                methodName, $"не найдено ровно одного метода вида {delegateType}; найдено {candidates.Length}");
        }

        Remember($"{type.FullName}.{methodName} -> {delegateType.Name}"); // The delegate is built from a real member.
        return candidates[0].CreateDelegate(delegateType, instance); // A delegate to the real product method.
    }

    /// <summary>Takes apart a product OperationResult: a success with a value or an exact refusal.</summary>
    public static object RequireOk(object? result, string what)
    {
        if (result is null)
            throw new InvalidOperationException($"P7801_NATIVE_RESULT_NULL: {what}");
        var type = result.GetType(); // The actual type of OperationResult<T>.
        var success = (bool)(type.GetProperty("IsSuccess")!.GetValue(result) ?? false); // Whether the product step is successful.
        var value = type.GetProperty("Value")!.GetValue(result); // The useful value of the product step.
        if (!success || value is null)
        {
            var code = type.GetProperty("ErrorCode")?.GetValue(result) as string ?? "<без кода>"; // The code of the product refusal.
            var message = type.GetProperty("ErrorMessage")?.GetValue(result) as string ?? "<без текста>"; // The text of the refusal.
            throw new InvalidOperationException($"P7801_NATIVE_REFUSED: {what}: {code}: {message}");
        }

        return value; // The value that the real product step returned.
    }

    /// <summary>
    /// It connects the standard step observer of the training unit by its exact name.
    /// This observer is called by the product inside the loop of steps and its result
    /// is not read by the product, so the connection does NOT change a single decision
    /// of the training: it only gives the experiment an honest counter of the actually started steps
    /// inside the run and not one computed after it.
    /// </summary>
    public static void AttachStepObserver(Type unitType, Action observe)
    {
        var property = unitType.GetProperty("OptimizerMutationSinkObserverForTesting",
            BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public)
            ?? throw new MissingNativeCapabilityException(unitType.Assembly.GetName().Name ?? "?",
                unitType.FullName ?? unitType.Name, "OptimizerMutationSinkObserverForTesting",
                "штатное свойство наблюдателя шага не найдено");
        var delegateType = property.PropertyType; // Exactly the kind of delegate that the product expects.
        var invoke = delegateType.GetMethod("Invoke")
            ?? throw new MissingNativeCapabilityException("System", delegateType.FullName ?? "?", "Invoke",
                "тип делегата наблюдателя не имеет метода Invoke");
        var parameters = invoke.GetParameters()
            .Select(parameter => System.Linq.Expressions.Expression.Parameter(parameter.ParameterType))
            .ToArray(); // The parameters of the product are accepted and not used: an observation without an intervention.
        var body = System.Linq.Expressions.Expression.Invoke(
            System.Linq.Expressions.Expression.Constant(observe)); // The only action is to mark a started step.
        var lambda = System.Linq.Expressions.Expression.Lambda(delegateType, body, parameters).Compile();
        property.SetValue(null, lambda); // The connection of the standard observer in the current execution flow.
        Remember($"{unitType.FullName}.OptimizerMutationSinkObserverForTesting"); // The member is reached.
    }

    /// <summary>Disconnects the step observer so that it does not outlive its arm.</summary>
    public static void DetachStepObserver(Type unitType)
    {
        var property = unitType.GetProperty("OptimizerMutationSinkObserverForTesting",
            BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public);
        property?.SetValue(null, null); // The observation ended together with the arm.
    }

    /// <summary>Remembers a touched member once, so that the inventory does not swell with repeats.</summary>
    private static void Remember(string member)
    {
        if (!Reached.Contains(member)) Reached.Add(member); // Each member is named in the inventory exactly once.
    }
}
