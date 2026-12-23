using System;
using NUnit.Framework;
using ReflecBeatSimulator.EditorTools;
using UnityEditor;

namespace ReflecBeatSimulator.Tests.EditMode
{
    public class EmulatorBuildSettingsTests
    {
        private AndroidArchitecture _architectures;
        private bool _useCustomKeystore;

        [SetUp]
        public void SetUp()
        {
            _architectures = PlayerSettings.Android.targetArchitectures;
            _useCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }

        [TearDown]
        public void TearDown()
        {
            PlayerSettings.Android.targetArchitectures = _architectures;
            PlayerSettings.Android.useCustomKeystore = _useCustomKeystore;
        }

        [Test]
        public void AddsX8664AndKeepsArm64()
        {
            using (new EmulatorBuildSettings())
            {
                Assert.That(PlayerSettings.Android.targetArchitectures,
                    Is.EqualTo(AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void UsesDebugKeyAndRestoresKeystoreChoice(bool useCustomKeystore)
        {
            PlayerSettings.Android.useCustomKeystore = useCustomKeystore;

            using (new EmulatorBuildSettings())
                Assert.That(PlayerSettings.Android.useCustomKeystore, Is.False);

            Assert.That(PlayerSettings.Android.useCustomKeystore, Is.EqualTo(useCustomKeystore));
        }

        [Test]
        public void RestoresArm64OnlyWhenTheBuildThrows()
        {
            Assert.Throws<InvalidOperationException>(() =>
            {
                using (new EmulatorBuildSettings())
                    throw new InvalidOperationException("build failed");
            });

            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
        }

        [Test]
        public void ReleaseCheckRejectsEmulatorSettingsAndPassesAfterRestore()
        {
            using (new EmulatorBuildSettings())
                Assert.That(() => BuildConfig.AssertLocked(), Throws.Exception.With.Message.Contains("ARM64 only"));

            Assert.That(() => BuildConfig.AssertLocked(), Throws.Nothing);
        }

        [Test]
        public void EmulatorApkHasItsOwnPath()
        {
            Assert.That(AndroidBuild.EmulatorApkPath, Is.Not.EqualTo(AndroidBuild.ApkPath));
        }
    }
}
