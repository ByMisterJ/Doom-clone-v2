using System;
using System.Collections.Generic;

public sealed class EarClipVertex
{
    #region ================== Variables

    // Posición
    private Vector2D pos;

    // ¿A lo largo de un sidedef?
    private Sidedef sidedef;

    // Listas
    private LinkedListNode<EarClipVertex> vertslink;
    private LinkedListNode<EarClipVertex> reflexlink;
    private LinkedListNode<EarClipVertex> eartiplink;

    #endregion

    #region ================== Properties

    public Vector2D Position { get { return pos; } }
    internal LinkedListNode<EarClipVertex> MainListNode { get { return vertslink; } }
    public bool IsReflex { get { return (reflexlink != null); } }
    public bool IsEarTip { get { return (eartiplink != null); } }
    internal Sidedef Sidedef { get { return sidedef; } set { sidedef = value; } }

    #endregion

    #region ================== Constructor / Disposer

    // Constructor de copia
    internal EarClipVertex(EarClipVertex v)
    {
        // Inicializar
        this.pos = v.pos;
        this.sidedef = v.sidedef;

        // No tenemos destructor
        GC.SuppressFinalize(this);
    }

    // Constructor de copia
    internal EarClipVertex(EarClipVertex v, Sidedef sidedef)
    {
        // Inicializar
        this.pos = v.pos;
        this.sidedef = sidedef;

        // No tenemos destructor
        GC.SuppressFinalize(this);
    }

    // Constructor
    internal EarClipVertex(Vector2D v, Sidedef sidedef)
    {
        // Inicializar
        this.pos = v;
        this.sidedef = sidedef;

        // No tenemos destructor
        GC.SuppressFinalize(this);
    }

    // Método de limpieza
    internal void Dispose()
    {
        reflexlink = null;
        eartiplink = null;
        vertslink = null;
        sidedef = null;
    }

    #endregion

    #region ================== Methods

    // Establece el nodo de lista enlazada principal
    internal void SetVertsLink(LinkedListNode<EarClipVertex> link)
    {
        this.vertslink = link;
    }

    // Elimina el elemento de todas las listas
    internal void Remove()
    {
        vertslink.List.Remove(vertslink);
        if (reflexlink != null) reflexlink.List.Remove(reflexlink);
        if (eartiplink != null) eartiplink.List.Remove(eartiplink);
        reflexlink = null;
        eartiplink = null;
        vertslink = null;
    }

    // Agrega a la lista de reflexos
    public void AddReflex(LinkedList<EarClipVertex> reflexes)
    {
#if DEBUG
        if (vertslink == null) throw new Exception();
#endif
        if (reflexlink == null) reflexlink = reflexes.AddLast(this);
    }

    // Elimina de la lista de reflexos
    internal void RemoveReflex()
    {
        if (reflexlink != null) reflexlink.List.Remove(reflexlink);
        reflexlink = null;
    }

    // Agrega a la lista de puntas de oreja
    internal void AddEarTip(LinkedList<EarClipVertex> eartips)
    {
#if DEBUG
        if (vertslink == null) throw new Exception();
#endif
        if (eartiplink == null) eartiplink = eartips.AddLast(this);
    }

    // Elimina de la lista de puntas de oreja
    internal void RemoveEarTip()
    {
        if (eartiplink != null) eartiplink.List.Remove(eartiplink);
        eartiplink = null;
    }

    #endregion
}