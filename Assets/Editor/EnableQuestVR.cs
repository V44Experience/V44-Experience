using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine.XR.OpenXR;

public class EnableQuestVR : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.v44experience.launcher");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        if (settings != null && settings.Manager != null)
        {
            XRPackageMetadataStore.AssignLoader(settings.Manager, typeof(OpenXRLoader).FullName, BuildTargetGroup.Android);
        }
    }
}
