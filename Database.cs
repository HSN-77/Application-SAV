using Microsoft.Data.Sqlite;


namespace SAV
{
    public static class Database
    {
        private const string ConnectionString = "Data Source = sav.db";
        public static SqliteConnection CreerConnexion()
        {
            var connexion = new SqliteConnection(ConnectionString);
            connexion.Open();

            using var cmd = connexion.CreateCommand();
            cmd.CommandText = "PRAGMA foreign_keys = ON;";
            cmd.ExecuteNonQuery();


            return connexion;
        }

        public static void Initialiser()

        {
            using var connexion = CreerConnexion();
            using var cmd = connexion.CreateCommand();
            cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS client (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            nom TEXT NOT NULL,
            prenom TEXT NOT NULL,
            email TEXT,
            telephone TEXT,
            site_user_id INTEGER

         );



            CREATE TABLE IF NOT EXISTS appareil (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            client_id INTEGER NOT NULL,
            type TEXT NOT NULL CHECK (type IN ('Console', 'Manette')),
            modele TEXT NOT NULL,
            numero_serie TEXT,
            site_order_id INTEGER,
            FOREIGN KEY (client_id) REFERENCES client (id) );


            CREATE TABLE IF NOT EXISTS reparation (
            id  INTEGER PRIMARY KEY AUTOINCREMENT,
            appareil_id INTEGER NOT NULL,
            panne_declaree TEXT NOT NULL,
            diagnostic TEXT,
            statut TEXT NOT NULL default 'Recu'
             CHECK (statut IN ('Recu','Diagnostic','AttentePiece','Repare','Restitue')),
            date_depot TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
            date_restitution TEXT,
            prix_devis REAL,
            FOREIGN KEY (appareil_id) REFERENCES appareil (id) );


            CREATE TABLE IF NOT EXISTS piece (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            nom TEXT NOT NULL,
            stock INTEGER NOT NULL DEFAULT 0,
            seuil_alerte INTEGER NOT NULL DEFAULT 2,
            prix_achat REAL
            );





            CREATE TABLE IF NOT EXISTS reparation_piece (
            reparation_id INTEGER  NOT NULL,
            piece_id INTEGER NOT NULL,
            quantite INTEGER NOT NULL DEFAULT 1,
            PRIMARY KEY (reparation_id, piece_id),
            FOREIGN KEY (reparation_id) REFERENCES reparation(id),
            FOREIGN KEY (piece_id) REFERENCES piece(id));";
            cmd.ExecuteNonQuery();

        }
    }
}
