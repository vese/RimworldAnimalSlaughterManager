#if NETFRAMEWORK
namespace System.Runtime.CompilerServices
{
    // Типы, которых нет в net472 и в Krafs.Rimworld.Ref: IsExternalInit — для `init`-сеттеров (C# 9),
    // RequiredMemberAttribute и CompilerFeatureRequiredAttribute — для `required`-членов (C# 11):
    // без них компилятор на каждом таком члене даёт CS0656.
    // В 1.7 (net10.0) типы есть во фреймворке — здесь файл компилируется пустым.
    internal static class IsExternalInit
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = false)]
    internal sealed class CompilerFeatureRequiredAttribute : Attribute
    {
        public CompilerFeatureRequiredAttribute(string featureName)
        {
            FeatureName = featureName;
        }

        public string FeatureName { get; }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Property, Inherited = false)]
    internal sealed class RequiredMemberAttribute : Attribute
    {
    }
}
#endif
