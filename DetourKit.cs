using System;
using System.Collections.Generic;
using System.Reflection;
using Il2CppInterop.Common;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.Runtime;
using Il2CppInterop.Runtime.Startup;
using RedLoader;

namespace EternalWinter;

/// <summary>
/// Native-detour helper adapted from Chronos by cyace84.
/// Harmony cannot safely patch this IL2CPP method because its season
/// duration values are passed by reference.
/// </summary>
internal static class DetourKit
{
    internal sealed class NativeHook<T> where T : Delegate
    {
        public T Original { get; set; } = null!;
        public T Body { get; }
        public IDetour Detour { get; set; } = null!;
        public IntPtr MethodInfoPtr { get; set; }

        public NativeHook(T body) => Body = body;
    }

    // Keep the hook and managed delegate alive for as long as native code uses them.
    private static readonly List<object> KeepAlive = new();

    internal static NativeHook<T>? Hook<T>(
        Type interopType,
        string methodName,
        Func<ParameterInfo[], bool> parameterMatch,
        T body) where T : Delegate
    {
        IDetour? detour = null;

        try
        {
            var method = FindMethod(interopType, methodName, parameterMatch);
            if (method == null)
            {
                RLog.Warning($"[EternalWinter] {interopType.Name}.{methodName}: interop method not found");
                return null;
            }

            var field = Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(method);
            if (field?.GetValue(null) is not IntPtr methodInfo || methodInfo == IntPtr.Zero)
            {
                RLog.Warning($"[EternalWinter] {interopType.Name}.{methodName}: method info unavailable");
                return null;
            }

            var nativePtr = GetMethodPointer(methodInfo);
            if (nativePtr == IntPtr.Zero)
            {
                RLog.Warning($"[EternalWinter] {interopType.Name}.{methodName}: native entry point unavailable");
                return null;
            }

            var hook = new NativeHook<T>(body) { MethodInfoPtr = methodInfo };

            detour = Il2CppInteropRuntime.Instance.DetourProvider.Create(nativePtr, body);
            hook.Detour = detour;
            detour.Apply();
            hook.Original = detour.GenerateTrampoline<T>();
            KeepAlive.Add(hook);

            RLog.Msg(System.Drawing.Color.Lime,
                $"[EternalWinter] hooked {interopType.Name}.{methodName} @0x{nativePtr.ToInt64():X}");

            return hook;
        }
        catch (Exception ex)
        {
            try { detour?.Dispose(); } catch { }
            RLog.Error($"[EternalWinter] failed to hook {interopType.Name}.{methodName}: {ex}");
            return null;
        }
    }

    private static MethodInfo? FindMethod(
        Type type,
        string name,
        Func<ParameterInfo[], bool> parameterMatch)
    {
        foreach (var method in type.GetMethods(
                     BindingFlags.Public | BindingFlags.NonPublic |
                     BindingFlags.Instance | BindingFlags.Static))
        {
            if (method.Name == name && parameterMatch(method.GetParameters()))
                return method;
        }

        return null;
    }

    private static unsafe IntPtr GetMethodPointer(IntPtr methodInfo)
    {
        try
        {
            MethodInfo? wrap = null;

            foreach (var method in typeof(UnityVersionHandler).GetMethods(
                         BindingFlags.Public | BindingFlags.Static))
            {
                var parameters = method.GetParameters();

                if (method.Name == "Wrap" &&
                    parameters.Length == 1 &&
                    parameters[0].ParameterType.IsPointer &&
                    method.ReturnType.Name.Contains("NativeMethodInfoStruct"))
                {
                    wrap = method;
                    break;
                }
            }

            if (wrap == null)
                return IntPtr.Zero;

            var pointerType = wrap.GetParameters()[0].ParameterType;
            var boxed = Pointer.Box((void*)methodInfo, pointerType);
            var wrapped = wrap.Invoke(null, new[] { boxed });
            var value = wrapped?.GetType().GetProperty("MethodPointer")?.GetValue(wrapped);

            return value is IntPtr pointer ? pointer : IntPtr.Zero;
        }
        catch (Exception ex)
        {
            RLog.Warning($"[EternalWinter] could not resolve native method pointer: {ex.Message}");
            return IntPtr.Zero;
        }
    }
}
