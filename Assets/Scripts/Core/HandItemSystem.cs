using System;
using UnityEngine;
using UnityEngine.InputSystem;

public interface IHandItem
{
    void OnEquip();
    void OnUnequip();
    void OnUsePrimary();
    void OnUseSecondary();
}

public class HandItemSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform handSocket;
    [SerializeField] private PlayerController playerController;

    [Header("Drop Settings")]
    [SerializeField] private float dropForwardOffset = 0.25f;
    [SerializeField] private float dropForwardImpulse = 1.5f;

    private GameObject currentItemObject;
    private IHandItem currentHandItem;
    private Rigidbody currentItemRigidbody;
    private Collider[] currentItemColliders;
    private bool[] originalColliderStates;

    public event Action<GameObject> OnItemEquipped;
    public event Action<GameObject> OnItemDropped;

    public Transform HandSocket => handSocket;
    public GameObject CurrentItemObject => currentItemObject;
    public IHandItem CurrentHandItem => currentHandItem;
    public bool HasItem => currentItemObject != null;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }
    }

    private void Update()
    {
        if (currentItemObject == null)
        {
            currentHandItem = null;
            return;
        }

        bool canAct = playerController == null || playerController.IsMovementEnabled;
        if (!canAct)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
        {
            DropCurrentItem();
            return;
        }

        Mouse mouse = Mouse.current;
        if (Cursor.lockState == CursorLockMode.Locked && mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                currentHandItem?.OnUsePrimary();
            }
            else if (mouse.rightButton.wasPressedThisFrame)
            {
                currentHandItem?.OnUseSecondary();
            }
        }
    }

    public void EquipItem(GameObject itemObj)
    {
        if (itemObj == null)
        {
            Debug.LogWarning("[HandItemSystem] EquipItem called with a null GameObject.", this);
            return;
        }

        if (handSocket == null)
        {
            Debug.LogWarning("[HandItemSystem] HandSocket is not assigned.", this);
            return;
        }

        if (currentItemObject == itemObj)
        {
            return;
        }

        if (currentItemObject != null)
        {
            DropCurrentItem();
        }

        currentItemObject = itemObj;
        currentHandItem = itemObj.GetComponent<IHandItem>() ?? itemObj.GetComponentInChildren<IHandItem>();

        currentItemRigidbody = itemObj.GetComponent<Rigidbody>();
        if (currentItemRigidbody != null)
        {
            if (!currentItemRigidbody.isKinematic)
            {
                currentItemRigidbody.linearVelocity = Vector3.zero;
                currentItemRigidbody.angularVelocity = Vector3.zero;
            }
            currentItemRigidbody.isKinematic = true;
        }

        currentItemColliders = itemObj.GetComponentsInChildren<Collider>(true);
        originalColliderStates = new bool[currentItemColliders.Length];
        for (int i = 0; i < currentItemColliders.Length; i++)
        {
            if (currentItemColliders[i] != null)
            {
                originalColliderStates[i] = currentItemColliders[i].enabled;
                currentItemColliders[i].enabled = false;
            }
        }

        itemObj.transform.SetParent(handSocket, false);
        itemObj.transform.localPosition = Vector3.zero;
        itemObj.transform.localRotation = Quaternion.identity;

        currentHandItem?.OnEquip();
        OnItemEquipped?.Invoke(currentItemObject);
    }

    public void DropCurrentItem()
    {
        ReleaseCurrentItem(applyDropPhysics: true);
    }

    public void ForceUnequipIfHolding(GameObject itemObj)
    {
        if (currentItemObject != null && currentItemObject == itemObj)
        {
            ReleaseCurrentItem(applyDropPhysics: false);
        }
    }

    public void ForceUnequipCurrentItem()
    {
        ReleaseCurrentItem(applyDropPhysics: false);
    }

    private void ReleaseCurrentItem(bool applyDropPhysics)
    {
        if (currentItemObject == null)
        {
            return;
        }

        GameObject droppedObj = currentItemObject;
        IHandItem droppedHandItem = currentHandItem;
        Rigidbody droppedRb = currentItemRigidbody;
        Collider[] colliders = currentItemColliders;
        bool[] colliderStates = originalColliderStates;

        currentItemObject = null;
        currentHandItem = null;
        currentItemRigidbody = null;
        currentItemColliders = null;
        originalColliderStates = null;

        droppedHandItem?.OnUnequip();

        if (droppedObj != null)
        {
            droppedObj.transform.SetParent(null, true);

            if (colliders != null && colliderStates != null)
            {
                int count = Mathf.Min(colliders.Length, colliderStates.Length);
                for (int i = 0; i < count; i++)
                {
                    if (colliders[i] != null)
                    {
                        colliders[i].enabled = colliderStates[i];
                    }
                }
            }

            if (applyDropPhysics)
            {
                if (handSocket != null)
                {
                    droppedObj.transform.position = handSocket.position + handSocket.forward * dropForwardOffset;
                }

                if (droppedRb != null)
                {
                    droppedRb.isKinematic = false;
                    if (handSocket != null && dropForwardImpulse > 0f)
                    {
                        droppedRb.AddForce(handSocket.forward * dropForwardImpulse, ForceMode.Impulse);
                    }
                }
            }
        }

        OnItemDropped?.Invoke(droppedObj);
    }
}
