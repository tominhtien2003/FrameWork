using UnityEngine;

public sealed class CyclicReferenceProbe : MonoBehaviour
{
    [System.Serializable]
    public sealed class Node
    {
        [SerializeReference] public Node next;
        public GameObject target;
    }

    [SerializeReference] public Node first;
    public GameObject last;
}
