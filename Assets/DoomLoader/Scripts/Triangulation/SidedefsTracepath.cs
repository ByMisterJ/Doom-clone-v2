using System.Collections.Generic;

public sealed class SidedefsTracePath : List<Sidedef>
{
    #region ================== Constants

    #endregion

    #region ================== Variables

    #endregion

    #region ================== Properties

    #endregion

    #region ================== Constructor / Disposer

    // Constructor
    public SidedefsTracePath()
    {
        // Inicializar
    }

    // Constructor
    public SidedefsTracePath(SidedefsTracePath p, Sidedef add) : base(p)
    {
        // Inicializar
        base.Add(add);
    }

    #endregion

    #region ================== Methods

    // Verifica si el polígono está cerrado
    public bool CheckIsClosed()
    {
        // There must be at least 2 sidedefs
        if (base.Count > 1)
        {
            // El sidedef final debe compartir un vértice con el primero
            return (base[0].Line.Start == base[base.Count - 1].Line.Start) ||
                   (base[0].Line.Start == base[base.Count - 1].Line.End) ||
                   (base[0].Line.End == base[base.Count - 1].Line.Start) ||
                   (base[0].Line.End == base[base.Count - 1].Line.End);
        }
        else
        {
            // No cerrado
            return false;
        }
    }

    // Crea un polígono a partir del camino
    public EarClipPolygon MakePolygon()
    {
        EarClipPolygon p = new EarClipPolygon();

        // ¿Hay algún lado?
        if (base.Count > 0)
        {
            // Agregar todos los lados
            for (int i = 0; i < base.Count; i++)
            {
                // ¿En el frente o en la espalda?
                if (base[i].IsFront)
                    p.AddLast(new EarClipVertex(base[i].Line.End.Position, base[i]));
                else
                    p.AddLast(new EarClipVertex(base[i].Line.Start.Position, base[i]));
            }
        }

        return p;
    }

    #endregion
}