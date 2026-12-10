namespace SchemaCompare.Core.Script
{
    /// <summary>
    /// The order statements must run in. Lower runs first.
    /// Drops go outside-in (keys, then dependents, then constraints, then tables) and creates go
    /// inside-out (sequences, tables, columns, constraints, modules, then foreign keys last).
    /// </summary>
    public enum ExecutionPhase
    {
        DropForeignKeys = 10,
        DropSequencesAndSynonyms = 20,
        DropProgrammableObjects = 30,
        DropIndexesAndConstraints = 40,
        DropTables = 50,
        CreateSequences = 60,
        CreateTables = 70,
        AlterTables = 80,
        CreateIndexesAndConstraints = 90,
        CreateOrAlterProgrammableObjects = 100,
        AddForeignKeys = 110,
        CreateSynonyms = 120,

        /// <summary>Data compare: rows that exist only in the target go first, children before parents.</summary>
        DataDelete = 130,

        /// <summary>Data compare: rows missing from the target, parents before children.</summary>
        DataInsert = 140,

        /// <summary>Data compare: rows that exist on both sides with different values.</summary>
        DataUpdate = 150
    }
}
