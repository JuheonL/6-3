using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerPickupDrop : MonoBehaviour
{
    [Header("Pickup Settings")]
    public Camera playerCamera;
    public Transform holdPoint;
    public float pickupRange = 3f;
    [Tooltip("조준이 약간 빗나가도 잡을 수 있도록 하는 구체 캐스트 반경")]
    public float pickupRadius = 0.3f;

    private ObjectGrabbable heldObject;

    void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (heldObject == null)
            {
                TryPickup();
            }
            else
            {
                DropObject();
            }
        }
    }

    void TryPickup()
    {
        if (playerCamera == null)
        {
            Debug.LogWarning("PlayerPickupDrop: playerCamera가 설정되지 않았습니다.");
            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));

        // 자기 자신(플레이어)의 콜라이더는 검사에서 제외
        int layerMask = ~(1 << gameObject.layer);

        if (Physics.SphereCast(ray, pickupRadius, out RaycastHit hit, pickupRange, layerMask))
        {
            ObjectGrabbable grabbable = hit.collider.GetComponentInParent<ObjectGrabbable>();

            if (grabbable != null)
            {
                heldObject = grabbable;
                heldObject.Pickup(holdPoint);
                Debug.Log($"{hit.collider.name} 집음");
            }
            else
            {
                Debug.Log($"{hit.collider.name}에는 ObjectGrabbable이 없습니다.");
            }
        }
        else
        {
            Debug.Log("주울 수 있는 물체가 없습니다.");
        }
    }

    void DropObject()
    {
        heldObject.Drop();
        heldObject = null;
    }

    void OnDrawGizmosSelected()
    {
        if (playerCamera == null)
            return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(ray.origin + ray.direction * pickupRange, pickupRadius);
        Gizmos.DrawLine(ray.origin, ray.origin + ray.direction * pickupRange);
    }
}
