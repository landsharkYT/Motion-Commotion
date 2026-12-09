using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MotionCommotion.Tests
{
    public sealed class ScriptOwnershipTests
    {
        [Test]
        public void FixedDropHandlersAreAuthoredAndBoundToTheirWorkspace()
        {
            var root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Gameplay/Gameplay.prefab");
            try
            {
                var workspace = root.GetComponentInChildren<BlockWorkspace>(true);
                var handlers = root.GetComponentsInChildren<ProgramDrop>(true).Cast<Component>()
                    .Concat(root.GetComponentsInChildren<PaletteDrop>(true)).ToArray();
                Assert.That(handlers.Length, Is.EqualTo(3));
                foreach (var handler in handlers)
                    Assert.That(new SerializedObject(handler).FindProperty("workspace").objectReferenceValue,
                        Is.SameAs(workspace), handler.name);
                Assert.That(root.GetComponentInChildren<UiTemplateScope>(true).Presentation, Is.Not.Null);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [Test]
        public void AuthoringReferencesAreSerializedPrivatelyAndSessionFeedbackIsReadOnly()
        {
            foreach (var type in new[]{typeof(GameplayScene), typeof(UiTemplates), typeof(WorkspaceSettings),
                typeof(LevelDefinition), typeof(PaletteDefinition), typeof(LevelEnvironment)})
            {
                Assert.That(type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly),
                    Is.Empty, type.Name + " exposes writable authoring fields");
                Assert.That(type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                    .Any(field => field.IsDefined(typeof(SerializeField))), Is.True, type.Name);
            }
            Assert.That(typeof(MotionCommotionSession).GetProperty("Feedback").CanWrite, Is.False);
            Assert.That(typeof(MotionCommotionSession).GetProperty("HasInvalidInputDraft").GetSetMethod(), Is.Null);
        }

        [Test]
        public void DynamicHandlersDoNotAdvertiseRuntimeDomainObjectsAsInspectorSettings()
        {
            foreach (var type in new[]{typeof(BlockDrag), typeof(FormulaDrop), typeof(DirectionAttachment),
                typeof(DirectionArrow), typeof(EquationSymbolDrag), typeof(EquationEditorDrop)})
            {
                Assert.That(type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
                    Is.Empty, type.Name);
                Assert.That(type.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Any(field => field.IsDefined(typeof(SerializeField))), Is.False, type.Name);
            }
        }
    }
}
