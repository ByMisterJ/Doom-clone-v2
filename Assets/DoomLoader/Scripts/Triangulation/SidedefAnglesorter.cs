using System;
using System.Collections.Generic;

public sealed class SidedefAngleSorter : IComparer<Sidedef>
{
    // Variables
    private Sidedef baseside;
    private Vertex basevertex;

    // Constructor
    public SidedefAngleSorter(Sidedef baseside, Vertex fromvertex)
    {
        // Inicializar
        this.baseside = baseside;
        this.basevertex = fromvertex;

        // No tenemos destructor
        GC.SuppressFinalize(this);
    }

    // Calcula el ángulo relativo entre dos lados
    private float CalculateRelativeAngle(Sidedef a, Sidedef b)
    {
        // Determinar ángulos
        float ana = a.Line.Angle; if (a.Line.End == basevertex) ana += Angle2D.PI;
        float anb = b.Line.Angle; if (b.Line.End == basevertex) anb += Angle2D.PI;

        // Tomar la diferencia entre los ángulos
        float n = Angle2D.Difference(ana, anb);

        // Obtener los vértices finales de línea a y b que no están conectados a basevertex
        Vector2D va = (a.Line.Start == basevertex ? a.Line.End.Position : a.Line.Start.Position);
        Vector2D vb = (b.Line.Start == basevertex ? b.Line.End.Position : b.Line.Start.Position);

        // Determinar la dirección de rotación
        bool dir = baseside.IsFront;
        if (baseside.Line.End == basevertex) dir = !dir;

        // Verificar hacia qué lado va el ángulo y ajustarlo según sea necesario
        float s = Line2D.GetSideOfLine(va, vb, basevertex.Position);
        if ((s < 0) && dir) n = Angle2D.PI2 - n;
        if ((s > 0) && !dir) n = Angle2D.PI2 - n;

        // Retornar resultado
        return n;
    }

    // Comparador
    public int Compare(Sidedef x, Sidedef y)
    {
        // De alguna manera, en una compilación de lanzamiento sin depurador adjunto,
        // el código anterior no siempre es igual cuando x == y... no preguntes.
        if (x == y) return 0;

        // Calcular ángulos
        float ax = CalculateRelativeAngle(baseside, x);
        float ay = CalculateRelativeAngle(baseside, y);

        // Comparar resultados
        return Math.Sign(ay - ax);
    }
}