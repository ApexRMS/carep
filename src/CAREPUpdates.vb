'*********************************************************************************************
' carep: SyncroSim Base Package for simulating the energy and protein dynamics of caribou.
'
' Copyright © 2007-2019 Apex Resource Management Solution Ltd. (ApexRMS). All rights reserved.
'
'*********************************************************************************************

Imports System.Reflection
Imports SyncroSim.Core

<ObfuscationAttribute(Exclude:=True, ApplyToMembers:=False)>
Partial Class CAREPUpdates
    Inherits DotNetUpdateProvider

    ''' <summary>
    ''' Final update to move a library from carep v2 (CAREP_ tables, schema version 1) to carep v3.
    ''' </summary>
    ''' <remarks>
    ''' Libraries from carep 2.1.27 or later already include the CAREP_OTHER fields that were added by
    ''' the last v2 schema update, so no further data changes are needed.  This update renames the
    ''' tables to the lower case package prefix, renames the columns that no longer match the SyncroSim
    ''' v3 naming rules, adds primary keys to the output tables, and recreates the indexes.
    ''' </remarks>
    <Update(0.101, "This is the final update to move from v2 to v3")>
    Public Shared Sub Update_0_101(ByVal store As DataStore)

        'Object names can no longer contain underscores.  This has to happen before the prefix change:
        'RenameTable() also renames the primary key to <name after the prefix>Id, so with the underscore
        'still in the name ACT_PEM_ID would become ACTId instead of ACTPEMId.
        RenameTable(store, "CAREP_ACT_PEM", "CAREP_ACTPEM")

        'This also renames each primary key to the v3 <DataSheetName>Id convention (for example,
        'SnowDepthID -> SNODEPId and StratumLabelXID -> StratumLabelXId), so no explicit renames are needed.
        RenameTablesWithPrefix(store, "CAREP_", "carep_")

        If (store.TableExists("carep_OTHER")) Then

            For Each c As String In New String() {"PTPCW", "RNCCTAN"}
                For Each a As String In New String() {"X", "Y"}
                    For Each m As String In New String() {"MAX", "MIN"}
                        store.ExecuteNonQuery(String.Format("ALTER TABLE carep_OTHER RENAME COLUMN {0}_{1}{2} TO {0}{1}{2}", c, a, m))
                    Next
                Next
            Next

        End If

        If (store.TableExists("carep_OutTimestep")) Then
            store.ExecuteNonQuery("ALTER TABLE carep_OutTimestep RENAME COLUMN STRATUM_ID TO STRATUMID")
        End If

        'The v2 output tables had no primary key, so rebuild them
        Dim outputs As String() = New String() {
            "OutHour", "OutPlantHour", "OutPlantTimestep", "OutPlantWithinTimestep", "OutStageTimestep",
            "OutStratumLactTimestep", "OutStratumPlantTimestep", "OutStratumTimestep", "OutTimestep"}

        For Each o As String In outputs
            AddPrimaryKeyColumn(store, "carep_" & o, o & "Id")
        Next

        'Recreate the indexes using the v3 names and columns
        Const RTT As String = "ScenarioId,Iteration,Timestep"
        Const RI As String = "ScenarioId,Iteration"
        Const STR As String = ",StratumId,StratumLabelXId,StratumLabelYId,StratumLabelZId"

        Dim indexes As String(,) = New String(,) {
            {"SNODEP", RTT}, {"FB", RTT}, {"DIET", RTT}, {"ADF", RTT}, {"BSA", RTT}, {"NDF", RTT},
            {"PNIT", RTT}, {"PDEG", RTT}, {"RUMEN", RI}, {"KP", RTT}, {"PCCIBY", RTT}, {"PCMAX", RTT},
            {"AR", RI}, {"StageInput", RI}, {"PTARSUM", RTT}, {"PARA", RTT}, {"Location", RTT},
            {"PREGLAC", RI}, {"OTHER", RI}, {"ACT", RTT},
            {"OutHour", RTT & STR},
            {"OutPlantHour", RTT & ",PlantId"},
            {"OutPlantTimestep", RTT & ",PlantId"},
            {"OutPlantWithinTimestep", RTT & ",PlantId"},
            {"OutStageTimestep", RTT & ",StageId"},
            {"OutStratumLactTimestep", RTT & STR},
            {"OutStratumPlantTimestep", RTT & STR & ",PlantId"},
            {"OutStratumTimestep", RTT & STR},
            {"OutTimestep", RTT}
        }

        For i As Integer = 0 To indexes.GetLength(0) - 1

            Dim table As String = "carep_" & indexes(i, 0)

            If (store.TableExists(table)) Then
                store.ExecuteNonQuery("DROP INDEX IF EXISTS CAREP_" & indexes(i, 0) & "_Index")
                store.ExecuteNonQuery("DROP INDEX IF EXISTS carep_" & indexes(i, 0) & "_Index")
                CreateIndex(store, table, indexes(i, 1).Split(","c))
            End If

        Next

        'Chart selections are saved under the chart variable names.  In v2 these were the chart item
        'names (e.g. "WTBODY: Body Wt. (kg)") but in v3 they are namespaced object names (e.g. carep_WTBODY).
        'The core update has already uppercased the criteria, and RenameChartVariable does the same.
        'Note that the include data keys end with the datasheet name (e.g. CAREP_STRATUM) and these are
        'already correct because the v3 table names are the same when uppercased.
        Dim chartVariables As String(,) = New String(,) {
            {"Snow Depth",                            "carep_SnowDepth"},
            {"WTBODY: Body Wt. (kg)",                 "carep_WTBODY"},
            {"WTCALF: Calf Wt. (kg)",                 "carep_WTCALF"},
            {"WTFAT: Fat Wt. (kg)",                   "carep_WTFAT"},
            {"WTFET: Fetus Wt. (kg)",                 "carep_WTFET"},
            {"WTGUT: Gut Contents Wt. (kg)",          "carep_WTGUT"},
            {"WTPRO: Dry protein Wt. (kg)",           "carep_WTPRO"},
            {"FI [p]: Total Forage Intake (g/d)",     "carep_FIp"},
            {"BYMEI [p]: Bypass MEI (kJ/d)",          "carep_BYMEIp"},
            {"CCMEI [p]: CC MEI (kJ/d)",              "carep_CCMEIp"},
            {"CWMEI [p]: CW MEI (kJ/d)",              "carep_CWMEIp"},
            {"MEI [p]: Total MEI (kJ/d)",             "carep_MEIp"},
            {"QM: Metabolizability Coeff. (propn)",   "carep_QM"},
            {"BYMNI [p]: Bypass MNI (g/d)",           "carep_BYMNIp"},
            {"CWMNI [p]: Cell Wall MNI (g/d)",        "carep_CWMNIp"},
            {"DPMNI [p]: Degradable MNI (g/d)",       "carep_DPMNIp"},
            {"MCMNI [p]: Microbial MNI (g/d)",        "carep_MCMNIp"},
            {"MNI [p]: Total MNI (g/d)",              "carep_MNIp"},
            {"UPMNI [p]: Undegradable MNI (g/d)",     "carep_UPMNIp"},
            {"TMLKPR: Target Milk Prod. (l/d)",       "carep_TMLKPR"},
            {"TMLKPRWT: Target Milk Prod. (ml/kg-d)", "carep_TMLKPRWT"}
        }

        For i As Integer = 0 To chartVariables.GetLength(0) - 1
            RenameChartVariable(store, chartVariables(i, 0), chartVariables(i, 1))
        Next

    End Sub

    ''' <summary>
    ''' Rebuilds a table so that it has an auto-increment primary key as its first column
    ''' </summary>
    Private Shared Sub AddPrimaryKeyColumn(ByVal store As DataStore, ByVal tableName As String, ByVal keyName As String)

        If (Not store.TableExists(tableName)) Then
            Return
        End If

        Dim info As DataTable = store.CreateDataTableFromQuery("PRAGMA table_info(" & tableName & ")", "TableInfo")
        Dim defs As New List(Of String)
        Dim names As New List(Of String)

        For Each dr As DataRow In info.Rows

            Dim n As String = CStr(dr("name"))

            If (String.Compare(n, keyName, StringComparison.OrdinalIgnoreCase) = 0) Then
                Return
            End If

            names.Add("[" & n & "]")
            defs.Add("[" & n & "] " & CStr(dr("type")))

        Next

        Dim tmp As String = tableName & "_pk_tmp"
        Dim cols As String = String.Join(",", names)

        store.ExecuteNonQuery("DROP TABLE IF EXISTS [" & tmp & "]")
        store.ExecuteNonQuery("CREATE TABLE [" & tmp & "]([" & keyName & "] INTEGER PRIMARY KEY AUTOINCREMENT," & String.Join(",", defs) & ")")
        store.ExecuteNonQuery("INSERT INTO [" & tmp & "](" & cols & ") SELECT " & cols & " FROM [" & tableName & "]")
        store.ExecuteNonQuery("DROP TABLE [" & tableName & "]")
        store.ExecuteNonQuery("ALTER TABLE [" & tmp & "] RENAME TO [" & tableName & "]")

    End Sub

End Class
