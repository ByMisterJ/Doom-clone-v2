using System;
using System.Collections.Generic;

[Serializable]
public sealed class EarClipPolygon : LinkedList<EarClipVertex>
{
    #region ================== Variables

    // Variables del árbol
    private List<EarClipPolygon> children;
    private bool inner;

    #endregion

    #region ================== Properties

    public List<EarClipPolygon> Children { get { return children; } }
    public bool Inner { get { return inner; } set { inner = value; } }

    #endregion

    #region ================== Constructors

    // Constructor
    internal EarClipPolygon()
    {
        // Inicializar
        children = new List<EarClipPolygon>();
    }

    // Constructor
    internal EarClipPolygon(EarClipPolygon p, EarClipVertex add) : base(p)
    {
        // Inicializar
        base.AddLast(add);
        children = new List<EarClipPolygon>();
    }

    #endregion

    #region ================== Methods

    // Fusiona un polígono en este
    public void Add(EarClipPolygon p)
    {
        // Inicializar
        foreach (EarClipVertex v in p) base.AddLast(v);
    }

    // Calcula el área
    public float CalculateArea()
    {
        // Multiplicar la coordenada x de cada vértice por la coordenada y del siguiente vértice.
        // Multiplicar la coordenada y de cada vértice por la coordenada x del siguiente vértice.
        // Restarlos.
        float result = 0.0f;
        int firstcalculated = 0;
        LinkedListNode<EarClipVertex> n1 = base.First;
        while (firstcalculated < 2)
        {
            LinkedListNode<EarClipVertex> n2 = n1.Next ?? base.First;
            float a = n1.Value.Position.x * n2.Value.Position.y;
            float b = n1.Value.Position.y * n2.Value.Position.x;
            result += a - b;
            n1 = n2;
            if (n2 == base.First) firstcalculated++;
        }
        return Math.Abs(result / 2.0f);
    }

    // This creates a bounding box from the outer polygon
    /*public RectangleF CreateBBox()
    {
        float left = float.MaxValue;
        float right = float.MinValue;
        float top = float.MaxValue;
        float bottom = float.MinValue;
        foreach (EarClipVertex v in this)
        {
            if (v.Position.x < left) left = v.Position.x;
            if (v.Position.x > right) right = v.Position.x;
            if (v.Position.y < top) top = v.Position.y;
            if (v.Position.y > bottom) bottom = v.Position.y;
        }
        return new RectangleF(left, top, right - left, bottom - top);
    }*/

    // ¿Punto dentro del polígono?
    // See: http://paulbourke.net/geometry/polygonmesh/index.html#insidepoly
    public bool Intersect(Vector2D p)
    {
        Vector2D v1 = base.Last.Value.Position;
        LinkedListNode<EarClipVertex> n = base.First;
        uint c = 0;
        Vector2D v2;

        // Iterar por todos los vértices
        while (n != null)
        {
            // Obtener el siguiente vértice
            v2 = n.Value.Position;

            // Verificar intersección
            if (v1.y != v2.y //mxd. Si la línea no es horizontal...
              && p.y > (v1.y < v2.y ? v1.y : v2.y) //mxd. ...Y el punto de prueba y intersecta con los límites y de la línea...
              && p.y <= (v1.y > v2.y ? v1.y : v2.y) //mxd
              && (p.x < (v1.x < v2.x ? v1.x : v2.x) || (p.x <= (v1.x > v2.x ? v1.x : v2.x) //mxd. ...Y el punto de prueba x está a la izquierda de la línea, o está dentro de los límites x de la línea y la intersecta
                    && (v1.x == v2.x || p.x <= ((p.y - v1.y) * (v2.x - v1.x) / (v2.y - v1.y) + v1.x)))))
                c++; //mxd. ...Contar la línea como cruzada

            // Mover al siguiente
            v1 = v2;
            n = n.Next;
        }

        // Dentro de este polígono cuando cruzamos un número impar de líneas del polígono
        if (c % 2 != 0)
        {
            // Verificar si no está dentro de los hijos
            foreach (EarClipPolygon child in children)
            {
                // ¿Dentro de este hijo? Entonces no está dentro de este polígono.
                if (child.Intersect(p)) return false;
            }

            // ¡Dentro del polígono!
            return true;
        }

        // No está dentro del polígono
        return false;
    }

    // Inserta un polígono si es hijo de este
    public bool InsertChild(EarClipPolygon p)
    {
        // El polígono debe tener al menos 1 vértice
        if (p.Count == 0) return false;

        // Verificar si puede insertarse en un nivel inferior
        foreach (EarClipPolygon child in children)
        {
            if (child.InsertChild(p)) return true;
        }

        // Verificar si puede insertarse aquí
        if (this.Intersect(p.First.Value.Position))
        {
            // Hacer el polígono inverso de este
            p.Inner = !inner;
            children.Add(p);
            return true;
        }

        // No se puede insertar como hijo
        return false;
    }

    #endregion
}