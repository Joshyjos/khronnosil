using UnityEngine;
using System.Collections;

public class ControladorMapa : MonoBehaviour
{
    [Header("Ajustes de Movimiento")]
    [SerializeField] private float velocidadMover = 5f;
    [SerializeField] private Vector3 offset = new Vector3(0, -1.2f, 0);

    [Header("Referencias")]
    [SerializeField] private MapaNodo nodoActual;

    private bool estaMoviendose = false;

    private EntradasMovimiento entradasMovimiento;
    
    private void Awake()
    {
        entradasMovimiento= new EntradasMovimiento();
    }

    private void OnEnable(){
        entradasMovimiento.Enable();
    }

    private void OnDisable(){
        entradasMovimiento.Disable();
    }

    void Start()
{
    if (nodoActual != null)
    {
        transform.position = nodoActual.transform.position + offset;
        // Activamos el nodo inicial
        nodoActual.jugadorEncima = true;
    }
}

    void Update()
    {
        if (estaMoviendose || nodoActual == null) return;

        // Movimiento a la DERECHA
        if ((entradasMovimiento.MovimientoM.Derecha.ReadValue<float>()>0) && nodoActual.derecha != null)
        {
            // Voltear a la derecha (escala normal)
            transform.localScale = new Vector3(1, 1, 1);
            MoverANodo(nodoActual.derecha);
        }
        // Movimiento a la IZQUIERDA
        else if ((entradasMovimiento.MovimientoM.Izquierda.ReadValue<float>()>0) && nodoActual.izquierda != null)
        {
            // Voltear a la izquierda (invertir escala X)
            transform.localScale = new Vector3(-1, 1, 1);
            MoverANodo(nodoActual.izquierda);
        }
    }

    private void MoverANodo(MapaNodo nuevoNodo)
    {
        StartCoroutine(RutinaMovimiento(nuevoNodo));
    }

    private IEnumerator RutinaMovimiento(MapaNodo destino)
{
    estaMoviendose = true;

    // 1. Avisamos al nodo actual que nos vamos
    if (nodoActual != null) nodoActual.jugadorEncima = false;

    Vector3 posicionFinal = destino.transform.position + offset;

    while (Vector3.Distance(transform.position, posicionFinal) > 0.01f)
    {
        transform.position = Vector3.MoveTowards(transform.position, posicionFinal, velocidadMover * Time.deltaTime);
        yield return null; 
    }

    transform.position = posicionFinal;
    nodoActual = destino;

    // 2. Avisamos al nuevo nodo que ya llegamos
    nodoActual.jugadorEncima = true;

    estaMoviendose = false;
}
}