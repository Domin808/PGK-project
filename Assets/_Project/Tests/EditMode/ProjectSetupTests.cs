using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace PGK.Tests
{
    public class ProjectSetupTests
    {
        const string ControlsPath = "Assets/_Project/Settings/Controls.inputactions";

        [TestCase(6, "Ground")]
        [TestCase(4, "Water")]
        [TestCase(8, "Hero")]
        [TestCase(9, "Interactable")]
        public void LayerHasExpectedName(int layer, string expectedName)
        {
            Assert.That(LayerMask.LayerToName(layer), Is.EqualTo(expectedName));
        }

        [TestCase("Hero/Select")]
        [TestCase("Hero/Order")]
        [TestCase("Hero/Point")]
        [TestCase("Camera/Pan")]
        [TestCase("Camera/Zoom")]
        [TestCase("Camera/CenterOnHero")]
        [TestCase("Interface/Cancel")]
        [TestCase("Interface/ToggleHints")]
        public void ControlsContainAction(string action)
        {
            // The importer adds one sub-asset named "Map/Action" for every input action.
            var names = AssetDatabase.LoadAllAssetsAtPath(ControlsPath).Select(asset => asset.name);

            Assert.That(names, Has.Member(action));
        }

        [TestCase("PGK.Game", "Assets/_Project/Scripts/PGK.Game.asmdef")]
        [TestCase("PGK.UI", "Assets/_Project/Scripts/UI/PGK.UI.asmdef")]
        [TestCase("PGK.Game.Editor", "Assets/_Project/Scripts/Editor/PGK.Game.Editor.asmdef")]
        [TestCase("PGK.Art.Editor", "Assets/_Project/Art/Editor/PGK.Art.Editor.asmdef")]
        [TestCase("PGK.Tests.EditMode", "Assets/_Project/Tests/EditMode/PGK.Tests.EditMode.asmdef")]
        [TestCase("PGK.Tests.PlayMode", "Assets/_Project/Tests/PlayMode/PGK.Tests.PlayMode.asmdef")]
        public void AssemblyIsDefined(string assembly, string expectedPath)
        {
            Assert.That(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assembly),
                Is.EqualTo(expectedPath));
        }

        [Test]
        public void IslandIsFirstSceneInBuild()
        {
            var first = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.enabled);

            Assert.That(first?.path, Is.EqualTo("Assets/_Project/Scenes/Island.unity"));
        }
    }
}
