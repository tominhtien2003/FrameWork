using UnityEngine;

namespace FrameWork
{
    [DisallowMultipleComponent]
    public sealed class TutorialTarget : MonoBehaviour
    {
        [SerializeField] private TutorialTargetID targetID;
        [SerializeField] private Transform anchor;

        public TutorialTargetID TargetID => targetID;
        public Transform Anchor => anchor != null ? anchor : transform;

    
        private void OnEnable()
        {
            TutorialEvent.OnActionRegisterTarget(this, 1);
        }

        private void OnDisable()
        {
            TutorialEvent.OnActionRegisterTarget(this, -1);
        }

        private void OnDestroy()
        {
            TutorialEvent.OnActionRegisterTarget(this, -1);
        }
    }
}
