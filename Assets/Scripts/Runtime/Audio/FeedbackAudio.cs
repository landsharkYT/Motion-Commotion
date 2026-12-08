using System;
using UnityEngine;
using UnityEngine.Events;

namespace MotionCommotion
{
    public enum FeedbackCue { None, Button, BlockPlaced, BlockRemoved, Run, Pause, Resume, Reset, Clear, EquationConfirmed, Won, Lost }
    [Serializable]
    public sealed class FeedbackSound
    {
        public FeedbackCue Cue;
        public AudioClip Clip;
        [Range(0,1)] public float Volume=1;
        public UnityEvent OnTriggered=new UnityEvent();
    }
    public sealed class FeedbackAudio : MonoBehaviour
    {
        [SerializeField] private MotionCommotionSession session;
        [SerializeField] private BlockWorkspace workspace;
        [SerializeField] private AudioSource uiSource,gameplaySource;
        [SerializeField] private FeedbackSound[] sounds=Array.Empty<FeedbackSound>();
        public event Action<FeedbackCue> Triggered;
        private void OnEnable()
        {
            if(workspace) workspace.Feedback+=Emit;
            if(!session) return;
            session.Started+=Run; session.Paused+=Pause; session.Resumed+=Resume;
            session.ResetCompleted+=Reset; session.Cleared+=Clear; session.AttemptCompleted+=Outcome;
        }
        private void OnDisable()
        {
            if(workspace) workspace.Feedback-=Emit;
            if(!session) return;
            session.Started-=Run; session.Paused-=Pause; session.Resumed-=Resume;
            session.ResetCompleted-=Reset; session.Cleared-=Clear; session.AttemptCompleted-=Outcome;
        }
        private void Run()=>Emit(FeedbackCue.Run);
        private void Pause()=>Emit(FeedbackCue.Pause);
        private void Resume()=>Emit(FeedbackCue.Resume);
        private void Reset()=>Emit(FeedbackCue.Reset);
        private void Clear()=>Emit(FeedbackCue.Clear);
        private void Outcome()
        { if(session.Attempt && session.Attempt.UsesLevel) Emit(session.Attempt.Outcome==AttemptOutcome.Won?FeedbackCue.Won:FeedbackCue.Lost); }
        public void Emit(FeedbackCue cue)
        {
            if(cue==FeedbackCue.None || !isActiveAndEnabled) return;
            Triggered?.Invoke(cue);
            foreach(var sound in sounds)
            {
                if(sound.Cue!=cue) continue;
                sound.OnTriggered.Invoke();
                if(sound.Clip) (cue==FeedbackCue.Won || cue==FeedbackCue.Lost?gameplaySource:uiSource).PlayOneShot(sound.Clip,sound.Volume);
            }
        }
    }
}
