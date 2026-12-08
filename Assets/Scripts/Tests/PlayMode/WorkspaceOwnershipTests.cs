using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MotionCommotion.Tests
{
    public sealed class WorkspaceOwnershipTests
    {
        private BlockWorkspace workspace;
        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("InGame");
            yield return null;
            workspace = Object.FindAnyObjectByType<BlockWorkspace>();
        }
        [UnityTearDown]
        public IEnumerator Unload() { yield return SceneManager.LoadSceneAsync("LevelEditor"); }

        [UnityTest]
        public IEnumerator DisablingWorkspaceCancelsGhostAndDoesNotAddFixedHandlersOnReenable()
        {
            var handlers = workspace.GetComponentsInChildren<ProgramDrop>(true);
            var template = workspace.GetComponentsInChildren<BlockDrag>().First();
            workspace.Gestures.BeginDrag(template.Payload, new PointerEventData(EventSystem.current)
                { pointerDrag = template.gameObject, position = template.transform.position });
            Assert.That(workspace.IsDragging, Is.True);
            workspace.enabled = false;
            Assert.That(workspace.IsDragging, Is.False);
            yield return null;
            Assert.That(workspace.GetComponentsInChildren<Transform>(true).Any(item => item.name == "DragGhost"), Is.False);
            workspace.enabled = true;
            yield return null;
            Assert.That(workspace.GetComponentsInChildren<ProgramDrop>(true), Is.EquivalentTo(handlers));
        }

        [UnityTest]
        public IEnumerator SharedPresentationSettingChangesNewDynamicInputsWithoutChangingFixedText()
        {
            var scope = workspace.GetComponentInParent<UiTemplateScope>();
            var original = scope.Presentation;
            var style = Object.Instantiate(original);
            ConfigurationAuthoring.Set(style, "inputSize", 19);
            ConfigurationAuthoring.Set(scope, "presentation", style);
            var heading = workspace.GetComponentsInChildren<Text>(true).Single(text => text.text == "Direction Blocks");
            int headingSize = heading.fontSize;
            try
            {
                workspace.Session.Program.Commands.Add(new Core.ProgramCommand(Core.CommandKind.Wait));
                workspace.Rebuild();
                yield return null;
                var input = workspace.ProgramContainer.GetComponentInChildren<InputField>();
                Assert.That(input.textComponent.fontSize, Is.EqualTo(19));
                Assert.That(heading.fontSize, Is.EqualTo(headingSize));
                Assert.That(original.InputSize, Is.EqualTo(14), "Authoring asset must remain unchanged");
            }
            finally
            {
                ConfigurationAuthoring.Set(scope, "presentation", original);
                Object.Destroy(style);
            }
        }
    }
}
