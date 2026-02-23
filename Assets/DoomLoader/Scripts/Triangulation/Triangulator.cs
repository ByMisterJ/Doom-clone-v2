using System.Collections.Generic;
using System;

public class Triangulator
{
    public static int[] islandvertices;
    public static List<Vector2D> vertices;
    public static Sidedef[] sidedefs;

    public void Triangulate(Sector s)
    {
        List<int> islandslist = new List<int>();
        List<Vector2D> verticeslist = new List<Vector2D>();
        List<Sidedef> sidedefslist = new List<Sidedef>();

        List<EarClipPolygon> polys = DoTrace(s);
        DoCutting(polys);

        foreach (EarClipPolygon p in polys)
            islandslist.Add(DoEarClip(p, verticeslist, sidedefslist));

        islandvertices = islandslist.ToArray();
        vertices = verticeslist;
        sidedefs = sidedefslist.ToArray();
    }

    #region ================== Tracing

    // Traza las líneas del sector para crear un árbol de polígonos
    private static List<EarClipPolygon> DoTrace(Sector s)
    {
        Dictionary<Sidedef, bool> todosides = new Dictionary<Sidedef, bool>(s.Sidedefs.Count);
        Dictionary<Vertex, Vertex> ignores = new Dictionary<Vertex, Vertex>();
        List<EarClipPolygon> root = new List<EarClipPolygon>();

        // Llenar el diccionario
        // El valor bool se usa para indicar líneas que han sido visitadas en el trazado
        foreach (Sidedef sd in s.Sidedefs) todosides.Add(sd, false);

        // Primero eliminar todos los lados que refieren al mismo sector en ambos lados de la línea
        RemoveDoubleSidedefReferences(todosides, s.Sidedefs);

        // Continuar hasta que todos los sidedefs hayan sido procesados
        while (todosides.Count > 0)
        {
            // Restablecer todos los indicadores de visita
            foreach (Sidedef sd in s.Sidedefs) if (todosides.ContainsKey(sd)) todosides[sd] = false;

            // Encontrar el vértice más a la derecha para comenzar el trazado.
            // Esto garantiza que comenzamos con un polígono exterior y solo
            // tenemos que verificar si está dentro de un polígono previamente encontrado.
            Vertex start = FindRightMostVertex(todosides, ignores);

            // ¿No se encontró más vértice de inicio posible?
            // Entonces salir con lo que tenemos hasta ahora.
            if (start == null) break;

            // Trazar para encontrar un polígono
            SidedefsTracePath path = DoTracePath(new SidedefsTracePath(), start, null, s, todosides);

            // Si el trazado no es posible (¿sector no cerrado?)
            // entonces agregar el inicio a la lista de ignorados e intentar de nuevo
            if (path == null)
            {
                // Ignorar vértice como inicio
                ignores.Add(start, start);
            }
            else
            {
                // Eliminar los lados encontrados en el camino
                foreach (Sidedef sd in path) todosides.Remove(sd);

                // Crear el polígono
                EarClipPolygon newpoly = path.MakePolygon();

                // Determinar dónde va este polígono en nuestro árbol
                foreach (EarClipPolygon p in root)
                {
                    // Insertar si pertenece como hijo
                    if (p.InsertChild(newpoly))
                    {
                        // Hecho
                        newpoly = null;
                        break;
                    }
                }

                // ¿Aún no insertado en nuestro árbol?
                if (newpoly != null)
                {
                    // Entonces agregarlo en el nivel raíz como polígono exterior
                    newpoly.Inner = false;
                    root.Add(newpoly);
                }
            }
        }

        // Retornar resultado
        return root;
    }

    // Traza recursivamente un camino
    // Retorna el TracePath resultante cuando la búsqueda está completa
    // o retorna null si no se encontró ningún camino.
    private static SidedefsTracePath DoTracePath(SidedefsTracePath history, Vertex fromhere, Vertex findme, Sector sector, Dictionary<Sidedef, bool> sides)
    {
        // ¿Encontramos el vértice al que estamos trazando?
        if (fromhere == findme) return history;

        // En la primera ejecución, findme es null (de lo contrario el trazado terminaría
        // inmediatamente al comenzar), por lo que se establece findme aquí en la primera ejecución.
        if (findme == null) findme = fromhere;

        // Crear una lista de lados que refieren al mismo sector
        List<Sidedef> allsides = new List<Sidedef>(fromhere.Linedefs.Count * 2);
        foreach (Linedef l in fromhere.Linedefs)
        {
            // ¿Debemos ir por el lado frontal o trasero?
            // ¡Esto es muy importante para la orientación en sentido horario del polígono!
            if (l.Start == fromhere)
            {
                // ¿Lado frontal de la línea conectado al sector?
                if ((l.Front != null) && (l.Front.Sector == sector))
                {
                    // Visitar aquí si no ha sido visitado aún
                    if (sides.ContainsKey(l.Front) && !sides[l.Front]) allsides.Add(l.Front);
                }
            }
            else
            {
                // ¿Lado trasero de la línea conectado al sector?
                if ((l.Back != null) && (l.Back.Sector == sector))
                {
                    // Visitar aquí si no ha sido visitado aún
                    if (sides.ContainsKey(l.Back) && !sides[l.Back]) allsides.Add(l.Back);
                }
            }
        }

        // ¿Hay una línea anterior disponible?
        if (history.Count > 0)
        {
            // Esto se hace para asegurar que el trazado funcione a lo largo de vértices compartidos
            // por más de 2 líneas/lados del mismo sector. Debemos continuar trazando a lo largo
            // del primer ángulo delta más pequeño. Esto ordena el ángulo delta más pequeño
            // al inicio de la lista.
            SidedefAngleSorter sorter = new SidedefAngleSorter(history[history.Count - 1], fromhere);
            allsides.Sort(sorter);
        }

        // Iterar por todas las líneas conectadas a este vértice
        foreach (Sidedef s in allsides)
        {
            // Marcar el sidedef como visitado y moverse al siguiente vértice
            sides[s] = true;
            SidedefsTracePath nextpath = new SidedefsTracePath(history, s);
            Vertex nextvertex = (s.Line.Start == fromhere ? s.Line.End : s.Line.Start);

            SidedefsTracePath result = DoTracePath(nextpath, nextvertex, findme, sector, sides);
            if (result != null) return result;
        }

        // No se encontró nada
        return null;
    }

    // Elimina todos los sidedefs que tienen un sidedef en el otro lado
    // de la misma línea que refiere al mismo sector. Estos se eliminan
    // porque son inútiles y hacen la triangulación ineficiente.
    private static void RemoveDoubleSidedefReferences(Dictionary<Sidedef, bool> todosides, ICollection<Sidedef> sides)
    {
        // Iterar por todos los lados
        foreach (Sidedef sd in sides)
        {
            // ¿Doble cara?
            if (sd.Other != null)
            {
                // ¿Referencia al mismo sector en ambos lados?
                if (sd.Sector == sd.Other.Sector)
                {
                    // Eliminar este
                    todosides.Remove(sd);
                }
            }
        }
    }

    // Encuentra el vértice más a la derecha para comenzar el trazado
    private static Vertex FindRightMostVertex(Dictionary<Sidedef, bool> sides, Dictionary<Vertex, Vertex> ignores)
    {
        Vertex found = null;

        // Iterar por todos los lados para encontrar el lado más a la derecha
        foreach (Sidedef sd in sides.Keys)
        {
            // ¿Primero encontrado?
            if ((found == null) && !ignores.ContainsKey(sd.Line.Start)) found = sd.Line.Start;
            if ((found == null) && !ignores.ContainsKey(sd.Line.End)) found = sd.Line.End;

            // ¿Comparar?
            if (found != null)
            {
                // Verificar si está más a la derecha que el anteriormente encontrado
                if ((sd.Line.Start.Position.x > found.Position.x) && !ignores.ContainsKey(sd.Line.Start)) found = sd.Line.Start;
                if ((sd.Line.End.Position.x > found.Position.x) && !ignores.ContainsKey(sd.Line.End)) found = sd.Line.End;
            }
        }

        // Retornar resultado
        return found;
    }

    #endregion

    #region ================== Cutting

    // Corta en polígonos externos para resolver polígonos internos y aplanar el árbol de polígonos
    private void DoCutting(List<EarClipPolygon> polys)
    {
        Queue<EarClipPolygon> todo = new Queue<EarClipPolygon>(polys);

        // Comenzar procesando polígonos externos
        while (todo.Count > 0)
        {
            // Obtener polígono externo a procesar
            EarClipPolygon p = todo.Dequeue();

            // ¿Hay polígonos internos con los que trabajar?
            if (p.Children.Count > 0)
            {
                // Iterar por todos los hijos
                foreach (EarClipPolygon c in p.Children)
                {
                    // Los hijos de los hijos son polígonos externos de nuevo,
                    // así que moverlos a la raíz y agregar para procesamiento
                    polys.AddRange(c.Children);
                    foreach (EarClipPolygon sc in c.Children) todo.Enqueue(sc);

                    // Eliminar del polígono interno
                    c.Children.Clear();
                }

                // Ahora hacer algunos cortes en este polígono para fusionar los polígonos internos
                MergeInnerPolys(p);
            }
        }
    }

    // Toma un polígono externo y un conjunto de polígonos internos para comenzar a cortar
    private static void MergeInnerPolys(EarClipPolygon p)
    {
        LinkedList<EarClipPolygon> todo = new LinkedList<EarClipPolygon>(p.Children);

        // Continuar hasta que no haya más polígonos internos para procesar
        while (todo.Count > 0)
        {
            // Encontrar el polígono interno con el vértice de mayor x
            LinkedListNode<EarClipPolygon> found = null;
            LinkedListNode<EarClipVertex> foundstart = null;
            LinkedListNode<EarClipPolygon> ip = todo.First;
            while (ip != null)
            {
                LinkedListNode<EarClipVertex> start = FindRightMostVertex(ip.Value);
                if ((foundstart == null) || (start.Value.Position.x > foundstart.Value.Position.x))
                {
                    // Se encontró un mejor inicio
                    found = ip;
                    foundstart = start;
                }

                // ¡Siguiente!
                ip = ip.Next;
            }

            // Eliminar de la lista de pendientes
            todo.Remove(found);

            // Obtener inicio y fin del corte
            SplitOuterWithInner(foundstart, p);
        }

        // Eliminar los hijos, ya deberían estar fusionados en el polígono
        p.Children.Clear();
    }

    // Encuentra el vértice más a la derecha en un polígono interno para usar como punto de inicio de corte.
    private static LinkedListNode<EarClipVertex> FindRightMostVertex(EarClipPolygon p)
    {
        LinkedListNode<EarClipVertex> found = p.First;
        LinkedListNode<EarClipVertex> v = found.Next;

        // Iterar por todos los vértices para encontrar el que tiene el mayor valor x
        while (v != null)
        {
            if (v.Value.Position.x > found.Value.Position.x) found = v;
            v = v.Next;
        }

        // Retornar resultado
        return found;
    }

    // Encuentra las coordenadas de corte y divide el polígono externo con vértices internos
    private static void SplitOuterWithInner(LinkedListNode<EarClipVertex> start, EarClipPolygon p)
    {
        LinkedListNode<EarClipVertex> insertbefore = null;
        float foundu = float.MaxValue;
        Vector2D foundpos = new Vector2D();

        // Crear una línea desde el inicio que va más allá del vértice más a la derecha de p
        LinkedListNode<EarClipVertex> pr = FindRightMostVertex(p);
        float startx = start.Value.Position.x;
        float endx = pr.Value.Position.x + 10.0f;
        Line2D starttoright = new Line2D(start.Value.Position, new Vector2D(endx, start.Value.Position.y));

        // Calcular un pequeño bono (0.1 píxel del mapa)
        float bonus = starttoright.GetNearestOnLine(new Vector2D(start.Value.Position.x + 0.1f, start.Value.Position.y));

        // Iterar por todas las líneas del polígono externo
        LinkedListNode<EarClipVertex> v1 = p.Last;
        LinkedListNode<EarClipVertex> v2 = p.First;
        while (v2 != null)
        {
            // Verificar si la línea va entre startx y endx
            if ((v1.Value.Position.x > startx || v2.Value.Position.x > startx) &&
               (v1.Value.Position.x < endx || v2.Value.Position.x < endx))
            {
                // Encontrar intersección
                Line2D pl = new Line2D(v1.Value.Position, v2.Value.Position);
                float u, ul;
                pl.GetIntersection(starttoright, out u, out ul);
                if (float.IsNaN(u))
                {
                    // Se encontró una línea perfectamente horizontal
                    // (paralela a la línea de escaneo de corte). Verificar si la línea
                    // se superpone con la línea de escaneo de corte.
                    if (v1.Value.Position.y == start.Value.Position.y)
                    {
                        // Esta es una situación excepcional que causa un pequeño problema, porque
                        // este podría ser un corte previo que se superpone con otra línea del
                        // mismo corte y debemos determinar con cuál de los dos nos uniremos.
                        // Si elegimos el incorrecto, el polígono ya no será válido y la triangulación fallará.

                        // Calcular la distancia de cada vértice en unidades
                        u = starttoright.GetNearestOnLine(v1.Value.Position);
                        ul = starttoright.GetNearestOnLine(v2.Value.Position);

                        // Descartar vértices antes de la línea de escaneo
                        if (u < 0.0f) u = float.MaxValue;
                        if (ul < 0.0f) ul = float.MaxValue;

                        float insert_u = Math.Min(u, ul);
                        Vector2D inserpos = starttoright.GetCoordinatesAt(insert_u);

                        // Verificar en qué dirección va la línea.
                        if (v1.Value.Position.x > v2.Value.Position.x)
                        {
                            // La línea va de derecha a izquierda (hacia nuestro punto de inicio)
                            // por lo que siempre debemos insertar nuestro corte después de esta línea.

                            // Si la siguiente línea sube, lo consideramos un mejor candidato que
                            // una línea horizontal que va de izquierda a derecha (la otra línea de corte)
                            // por lo que le damos un pequeño bono.
                            LinkedListNode<EarClipVertex> v3 = v2.Next ?? v2.List.First;
                            if (v3.Value.Position.y < v2.Value.Position.y)
                                insert_u -= bonus;

                            // Recordar esto cuando es una coincidencia más cercana
                            if (insert_u <= foundu)
                            {
                                insertbefore = v2.Next ?? v2.List.First;
                                foundu = insert_u;
                                foundpos = inserpos;
                            }
                        }
                        else
                        {
                            // La línea va de izquierda a derecha (alejándose de nuestro punto de inicio)
                            // por lo que siempre debemos insertar nuestro corte antes de esta línea.

                            // Si la línea anterior baja, lo consideramos un mejor candidato que
                            // una línea horizontal que va de derecha a izquierda (la otra línea de corte)
                            // por lo que le damos un pequeño bono.
                            LinkedListNode<EarClipVertex> v3 = v1.Previous ?? v1.List.Last;
                            if (v3.Value.Position.y > v1.Value.Position.y)
                                insert_u -= bonus;

                            // Recordar esto cuando es una coincidencia más cercana
                            if (insert_u <= foundu)
                            {
                                insertbefore = v2;
                                foundu = insert_u;
                                foundpos = inserpos;
                            }
                        }
                    }
                }
                // ¿Se encontró una coincidencia más cercana?
                else if ((ul >= 0.0f) && (ul <= 1.0f) && (u > 0.0f) && (u <= foundu))
                {
                    // Se encontró una intersección más cercana
                    insertbefore = v2;
                    foundu = u;
                    foundpos = starttoright.GetCoordinatesAt(u);
                }
            }

            // Siguiente
            v1 = v2;
            v2 = v2.Next;
        }

        // ¿Se encontró algo?
        if (insertbefore != null)
        {
            Sidedef sd = (insertbefore.Previous == null) ? insertbefore.List.Last.Value.Sidedef : insertbefore.Previous.Value.Sidedef;

            // Encontrar la posición donde debemos dividir el polígono externo
            EarClipVertex split = new EarClipVertex(foundpos, null);

            // Insertar vértices de división manual
            p.AddBefore(insertbefore, new EarClipVertex(split, sd));

            // Comenzar a insertar desde el inicio
            v1 = start;
            do
            {
                // Insertar vértice del polígono interno
                p.AddBefore(insertbefore, new EarClipVertex(v1.Value));
                v1 = (v1.Next ?? v1.List.First);
            } while (v1 != start);

            // Insertar vértices de división manual
            p.AddBefore(insertbefore, new EarClipVertex(start.Value, sd));
            if (split.Position != insertbefore.Value.Position)
                p.AddBefore(insertbefore, new EarClipVertex(split, sd));
        }
    }

    #endregion

    #region ================== Ear Clipping

    // Recorta un polígono y retorna los triángulos
    // El polígono no puede tener agujeros ni islas
    // See: http://www.geometrictools.com/Documentation/TriangulationByEarClipping.pdf
    private int DoEarClip(EarClipPolygon poly, List<Vector2D> verticeslist, List<Sidedef> sidedefslist)
    {
        LinkedList<EarClipVertex> verts = new LinkedList<EarClipVertex>();
        List<EarClipVertex> convexes = new List<EarClipVertex>(poly.Count);
        LinkedList<EarClipVertex> reflexes = new LinkedList<EarClipVertex>();
        LinkedList<EarClipVertex> eartips = new LinkedList<EarClipVertex>();
        LinkedListNode<EarClipVertex> n2;
        EarClipVertex[] t;
        int countvertices = 0;

        // Iterar por todos los vértices para llenar la lista
        foreach (EarClipVertex vec in poly)
            vec.SetVertsLink(verts.AddLast(vec));

        // Eliminar líneas de longitud cero, estas causarán problemas
        LinkedListNode<EarClipVertex> n1 = verts.First;
        do
        {
            // Continuar hasta que se eliminen las líneas adyacentes de longitud cero
            n2 = n1.Next ?? verts.First;
            Vector2D d = n1.Value.Position - n2.Value.Position;
            while ((Math.Abs(d.x) < 0.00001f) && (Math.Abs(d.y) < 0.00001f))
            {
                n2.Value.Remove();
                n2 = n1.Next ?? verts.First;
                if (n2 != null) d = n1.Value.Position - n2.Value.Position; else break;
            }

            // ¡Siguiente!
            n1 = n2;
        }
        while (n1 != verts.First);

        // Optimización: Los vértices que tienen líneas con el
        // mismo ángulo son inútiles. ¡Eliminarlos!
        n1 = verts.First;
        while (n1 != null)
        {
            // Obtener el siguiente vértice
            n2 = n1.Next;

            // Obtener triángulo para v
            t = GetTriangle(n1.Value);

            // Verificar si ambas líneas tienen el mismo ángulo
            Line2D a = new Line2D(t[0].Position, t[1].Position);
            Line2D b = new Line2D(t[1].Position, t[2].Position);
            if (Math.Abs(Angle2D.Difference(a.GetAngle(), b.GetAngle())) < 0.00001f)
            {
                // Mismos ángulos, eliminar vértice
                n1.Value.Remove();
            }

            // ¡Siguiente!
            n1 = n2;
        }

        // Iterar por todos los vértices para determinar reflex o convex
        foreach (EarClipVertex vv in verts)
        {
            // Agregar a la lista de reflexo o convexo
            if (IsReflex(GetTriangle(vv))) vv.AddReflex(reflexes); else convexes.Add(vv);
        }

        // Iterar por todos los vértices convexos para ver si son puntas de oreja
        foreach (EarClipVertex cv in convexes)
        {
            // Agregar cuando es una oreja válida
            t = GetTriangle(cv);
            if (CheckValidEar(t, reflexes)) cv.AddEarTip(eartips);
        }

/*#if DEBUG
        if (OnShowPolygon != null) OnShowPolygon(verts);
#endif*/

        // Procesar orejas hasta terminar
        while ((eartips.Count > 0) && (verts.Count > 2))
        {
            // Obtener la siguiente oreja
            EarClipVertex v = eartips.First.Value;
            t = GetTriangle(v);

            // Solo guardar este triángulo cuando tiene área
            if (TriangleHasArea(t))
            {
                // Agregar oreja como triángulo
                AddTriangleToList(t, verticeslist, sidedefslist, (verts.Count == 3));
                countvertices += 3;
            }

            // Eliminar esta oreja de todas las listas
            v.Remove();
            EarClipVertex v1 = t[0];
            EarClipVertex v2 = t[2];

/*#if DEBUG
            if (TriangleHasArea(t))
            {
                if (OnShowEarClip != null) OnShowEarClip(t, verts);
            }
#endif*/

            // Probar el primer vecino
            EarClipVertex[] t1 = GetTriangle(v1);
            //bool t1a = true;	//TriangleHasArea(t1);
            if (/*t1a && */IsReflex(t1))
            {
                // Listar como reflexo si aún no está listado
                if (!v1.IsReflex) v1.AddReflex(reflexes);
                v1.RemoveEarTip();
            }
            else
            {
                // Eliminar de los reflexos
                v1.RemoveReflex();
            }

            // Probar el segundo vecino
            EarClipVertex[] t2 = GetTriangle(v2);
            //bool t2a = true;	//TriangleHasArea(t2);
            if (/*t2a && */IsReflex(t2))
            {
                // Listar como reflexo si aún no está listado
                if (!v2.IsReflex) v2.AddReflex(reflexes);
                v2.RemoveEarTip();
            }
            else
            {
                // Eliminar de los reflexos
                v2.RemoveReflex();
            }

            // Verificar si algún vecino se ha convertido en una oreja válida o inválida
            if (!v1.IsReflex && (/*!t1a || */CheckValidEar(t1, reflexes))) v1.AddEarTip(eartips); else v1.RemoveEarTip();
            if (!v2.IsReflex && (/*!t2a || */CheckValidEar(t2, reflexes))) v2.AddEarTip(eartips); else v2.RemoveEarTip();
        }

/*#if DEBUG
        if (OnShowRemaining != null) OnShowRemaining(verts);
#endif*/

        // Liberar los vértices restantes
        foreach (EarClipVertex ecv in verts) ecv.Dispose();

        // Retornar el número de vértices en el resultado
        return countvertices;
    }

    // Verifica si una oreja dada es válida (sin intersecciones desde vértices reflexos)
    private static bool CheckValidEar(EarClipVertex[] t, LinkedList<EarClipVertex> reflexes)
    {
        //mxd
        Vector2D pos0 = t[0].Position;
        Vector2D pos1 = t[1].Position;
        Vector2D pos2 = t[2].Position;
        Vector2D vpos;
        LinkedListNode<EarClipVertex> p;

        // Go for all reflex vertices
        foreach (EarClipVertex rv in reflexes)
        {
            // ¿No es una de las esquinas del triángulo?
            if ((rv.Position != pos0) && (rv.Position != pos1) && (rv.Position != pos2))
            {
                // Retornar false en intersección

                // Verifica si un punto está dentro de un triángulo
                // Cuando el punto está en un borde del triángulo, depende de las líneas
                // adyacentes al punto si se considera dentro o no
                // NOTA: ¡los vértices en t deben estar en orden horario!

                // Si el triángulo no tiene área, nunca puede haber un punto dentro
                if (TriangleHasArea(t))
                {
                    //mxd
                    pos0 = t[0].Position;
                    pos1 = t[1].Position;
                    pos2 = t[2].Position;
                    p = rv.MainListNode;
                    vpos = p.Value.Position;

                    //mxd. Verificar límites primero...
                    if (vpos.x < Math.Min(pos0.x, Math.Min(pos1.x, pos2.x)) ||
                        vpos.x > Math.Max(pos0.x, Math.Max(pos1.x, pos2.x)) ||
                        vpos.y < Math.Min(pos0.y, Math.Min(pos1.y, pos2.y)) ||
                        vpos.y > Math.Max(pos0.y, Math.Max(pos1.y, pos2.y))) continue;

                    float lineside01 = Line2D.GetSideOfLine(pos0, pos1, vpos);
                    float lineside12 = Line2D.GetSideOfLine(pos1, pos2, vpos);
                    float lineside20 = Line2D.GetSideOfLine(pos2, pos0, vpos);
                    float u_on_line = 0.5f;

                    // Si el punto p está en la línea de un borde, encontrar dónde en el segmento del borde está p.
                    if (lineside01 == 0.0f)
                        u_on_line = Line2D.GetNearestOnLine(pos0, pos1, vpos);
                    else if (lineside12 == 0.0f)
                        u_on_line = Line2D.GetNearestOnLine(pos1, pos2, vpos);
                    else if (lineside20 == 0.0f)
                        u_on_line = Line2D.GetNearestOnLine(pos2, pos0, vpos);

                    // Si alguno de los resultados de lineside es 0, significa que el punto p está en ese borde y
                    // necesitamos verificar si las líneas adyacentes al punto p están en el triángulo o no.
                    // Si las líneas intersectan el triángulo, también consideramos el punto como interior.
                    if (lineside01 == 0.0f || lineside12 == 0.0f || lineside20 == 0.0f)
                    {
                        // Cuando el punto p está fuera del segmento del borde, entonces no está dentro del triángulo
                        if (u_on_line < 0.0f || u_on_line > 1.0f) continue;

                        // El punto p está en un segmento de borde. Debemos decidir por sus líneas si lo llamamos dentro o fuera del triángulo.
                        LinkedListNode<EarClipVertex> p1 = p.Previous ?? p.List.Last;
                        if (LineInsideTriangle(t, vpos, p1.Value.Position)) return false;

                        LinkedListNode<EarClipVertex> p2 = p.Next ?? p.List.First;
                        if (LineInsideTriangle(t, vpos, p2.Value.Position)) return false;

                        continue;
                    }

                    if (lineside01 < 0.0f && lineside12 < 0.0f && lineside20 < 0.0f) return false;
                }
            }
        }

        // ¡Oreja válida!
        return true;
    }

    // Retorna el triángulo de array de 3 vértices para una oreja
    private static EarClipVertex[] GetTriangle(EarClipVertex v)
    {
        return new[]
        {
                (v.MainListNode.Previous == null) ? v.MainListNode.List.Last.Value : v.MainListNode.Previous.Value,
                v,
                (v.MainListNode.Next == null) ? v.MainListNode.List.First.Value : v.MainListNode.Next.Value
            };
    }

    // Verifica si un vértice es reflexo (esquina > 180 grados) o convexo (esquina < 180 grados)
    private static bool IsReflex(EarClipVertex[] t)
    {
        // Retornar true cuando la esquina es > 180 grados
        return (Line2D.GetSideOfLine(t[0].Position, t[2].Position, t[1].Position) < 0.0f);
    }

    // Verifica si una línea está dentro de un triángulo (tocar el triángulo está permitido)
    // NOTA: Ya sabemos que p1 está en un segmento de borde del triángulo
    private static bool LineInsideTriangle(EarClipVertex[] t, Vector2D p1, Vector2D p2)
    {
        float s01 = Line2D.GetSideOfLine(t[0].Position, t[1].Position, p2);
        float s12 = Line2D.GetSideOfLine(t[1].Position, t[2].Position, p2);
        float s20 = Line2D.GetSideOfLine(t[2].Position, t[0].Position, p2);
        float p2_on_edge = 2.0f;        // en algún lugar fuera del rango 0 .. 1
        float p1_on_same_edge = 2.0f;

        // Probar si p2 está dentro del triángulo
        if ((s01 < 0.0f) && (s12 < 0.0f) && (s20 < 0.0f))
        {
            // La línea está dentro del triángulo, porque p2 lo está
            return true;
        }

        // Probar si p2 está en un borde del triángulo y si lo está
        // queremos saber dónde en el segmento del borde está p2
        if (s01 == 0.0f)
        {
            p2_on_edge = Line2D.GetNearestOnLine(t[0].Position, t[1].Position, p2);
            p1_on_same_edge = Line2D.GetSideOfLine(t[0].Position, t[1].Position, p1);
        }
        else if (s12 == 0.0f)
        {
            p2_on_edge = Line2D.GetNearestOnLine(t[1].Position, t[2].Position, p2);
            p1_on_same_edge = Line2D.GetSideOfLine(t[1].Position, t[2].Position, p1);
        }
        else if (s20 == 0.0f)
        {
            p2_on_edge = Line2D.GetNearestOnLine(t[2].Position, t[0].Position, p2);
            p1_on_same_edge = Line2D.GetSideOfLine(t[2].Position, t[0].Position, p1);
        }

        // ¿Está p2 realmente en el segmento del borde?
        if ((p2_on_edge >= 0.0f) && (p2_on_edge <= 1.0f))
        {
            // Si p1 está en el mismo borde (o la línea ilimitada de ese borde)
            // entonces la línea no está dentro de este triángulo.
            if (p1_on_same_edge == 0.0f)
                return false;
        }

        // Realizar una prueba completa de intersección línea-triángulo
        // Ya sabemos que p1 no está dentro del triángulo (posiblemente en un borde)
        Line2D p = new Line2D(p1, p2);
        Line2D t01 = new Line2D(t[0].Position, t[1].Position);
        Line2D t12 = new Line2D(t[1].Position, t[2].Position);
        Line2D t20 = new Line2D(t[2].Position, t[0].Position);
        float pu, pt;

        //mxd. Probar intersecciones
        if (t01.GetIntersection(p, out pu, out pt)) return true;
        if (t12.GetIntersection(p, out pu, out pt)) return true;
        if (t20.GetIntersection(p, out pu, out pt)) return true;

        return false;
    }

    // Verifica si el triángulo tiene un área mayor que 0
    private static bool TriangleHasArea(EarClipVertex[] t)
    {
        Vector2D tp0 = t[0].Position;
        Vector2D tp1 = t[1].Position;
        Vector2D tp2 = t[2].Position;

        return ((tp0.x * (tp1.y - tp2.y) +
                 tp1.x * (tp2.y - tp0.y) +
                 tp2.x * (tp0.y - tp1.y)) != 0.0f);
    }

    // Agrega un array de vértices
    private static void AddTriangleToList(EarClipVertex[] triangle, List<Vector2D> verticeslist, List<Sidedef> sidedefslist, bool last)
    {
        //mxd
        EarClipVertex v0 = triangle[0];
        EarClipVertex v1 = triangle[1];
        EarClipVertex v2 = triangle[2];

        // Crear triángulo
        verticeslist.Add(v0.Position);
        sidedefslist.Add(v0.Sidedef);
        verticeslist.Add(v1.Position);
        sidedefslist.Add(v1.Sidedef);
        verticeslist.Add(v2.Position);
        sidedefslist.Add(!last ? null : v2.Sidedef);

        // Modificar el primer earclipvertex de este triángulo, ya no se encuentra a lo largo de un sidedef
        v0.Sidedef = null;
    }

    #endregion
}
