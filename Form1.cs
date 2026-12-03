using Microsoft.Data.Sqlite;
using System.Data;

namespace SAV
{
    public partial class Form1 : Form
    {
        DataGridView grille = new();
        TextBox txtNom = new(), txtPrenom = new(), txtModele = new(), txtPanne = new();
        ComboBox cbType = new(), cbStatut = new();
        Button btnAjouter = new(), btnStatut = new(), btnSupprimer = new();

        public Form1()
        {
            InitializeComponent();
            Text = "SAV - Réparation de consoles et manettes";
            Width = 1100; Height = 600;

            grille.Dock = DockStyle.Fill;
            grille.ReadOnly = true;
            grille.AllowUserToAddRows = false;
            grille.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grille.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            Controls.Add(grille);


            var panneau = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };

            txtNom.PlaceholderText = "Nom";
            txtPrenom.PlaceholderText = "Prénom";
            txtModele.PlaceholderText = "Modèle (ex:PS5)";
            txtPanne.PlaceholderText = "Panne déclarée";
            txtPanne.Width = 250;


            cbType.DropDownStyle = ComboBoxStyle.DropDownList;
            cbType.Items.AddRange(new object[] { "Console", "Manette" });
            cbType.Width = 90;



            btnAjouter.Text = "Ajouter le dossier";
            btnAjouter.AutoSize = true;
            btnAjouter.Click += Ajouter;

            cbStatut.DropDownStyle = ComboBoxStyle.DropDownList;
            cbStatut.Items.AddRange(new object[] { "Reçu", "Diagnostic", "Attente Piece", "Repare", "Restitue" });
            cbStatut.SelectedIndex = 0;
            cbStatut.Width = 110;

            btnStatut.Text = "Appliquer ce statut au dossier selectionné";
            btnStatut.AutoSize = true;
            btnStatut.Click += ChangerStatut;

            btnSupprimer.Text = "Supprimer le dossier sélectionné";
            btnSupprimer.AutoSize = true;
            btnSupprimer.Click += Supprimer;

            panneau.Controls.AddRange(new Control[] { txtNom, txtPrenom, cbType, txtModele, txtPanne, btnAjouter, cbStatut, btnStatut, btnSupprimer });
            Controls.Add(panneau);


            Charger();

        }







        void Charger()
        {
            using var cx = Database.CreerConnexion();
            using var cmd = cx.CreateCommand();
            cmd.CommandText = @"
                SELECT r.id AS Dossier,
                       c.nom || ' ' || c.prenom AS Client,
                       a.type AS Type,
                       a.modele AS Modele,
                       r.panne_declaree AS Panne,
                       r.statut AS Statut,
                       r.date_depot AS Depot
                FROM reparation r
                JOIN appareil a ON a.id = r.appareil_id
                JOIN client c ON c.id = a.client_id
                ORDER BY r.id DESC";
            var table = new DataTable();
            table.Load(cmd.ExecuteReader());
            grille.DataSource = table;
        }

        void Ajouter(object? sender, EventArgs e)
        {
            if (txtNom.Text == "" || txtModele.Text == "" || txtPanne.Text == "" || cbType.SelectedItem == null)
            {
                MessageBox.Show("Remplis le nom, le type, le modèle et la panne.");
                return;
            }

            using var cx = Database.CreerConnexion();
            using var tr = cx.BeginTransaction();


            long clientId = TrouverOuCreerClient(cx, tr, txtNom.Text.Trim(), txtPrenom.Text.Trim());


            long appareilId = Inserer(cx, tr,
                "INSERT INTO appareil (client_id, type, modele) VALUES (@c, @t, @m); SELECT last_insert_rowid();",
                ("@c", clientId), ("@t", cbType.SelectedItem!.ToString()!), ("@m", txtModele.Text));

            Inserer(cx, tr,
                "INSERT INTO reparation (appareil_id, panne_declaree) VALUES (@a, @p); SELECT last_insert_rowid();",
                ("@a", appareilId), ("@p", txtPanne.Text));

            tr.Commit();

            txtNom.Clear(); txtPrenom.Clear(); txtModele.Clear(); txtPanne.Clear();
            Charger();

        }


        static long Inserer(SqliteConnection cx, SqliteTransaction tr, string sql, params (string nom, object valeur)[] parametres)
        {
            using var cmd = cx.CreateCommand();
            cmd.Transaction = tr;
            cmd.CommandText = sql;
            foreach (var (nom, valeur) in parametres)
                cmd.Parameters.AddWithValue(nom, valeur);
            return (long)cmd.ExecuteScalar()!;
        }

        void ChangerStatut(object? sender, EventArgs e)
        {
            if (grille.CurrentRow == null)
            {
                MessageBox.Show("Sélectionne d'abord un dossier dans le tableau.");
                return;
            }

            int id = Convert.ToInt32(grille.CurrentRow.Cells["Dossier"].Value);
            string statut = cbStatut.SelectedItem!.ToString()!;

            using var cx = Database.CreerConnexion();
            using var cmd = cx.CreateCommand();
            cmd.CommandText = @"UPDATE reparation
                                SET statut = @s,
                                    date_restitution = CASE WHEN @s = 'Restitue' THEN CURRENT_TIMESTAMP ELSE NULL END
                                WHERE id = @id";
            cmd.Parameters.AddWithValue("@s", statut);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();

            Charger();
        }

        void Supprimer(object? sender, EventArgs e)
        {
            if (grille.CurrentRow == null)
            {
                MessageBox.Show("Sélectionne d'abord un dossier dans le tableau.");
                return;
            }

            if (MessageBox.Show("Supprimer ce dossier ?", "Confirmation",
                MessageBoxButtons.YesNo) != DialogResult.Yes)
                return;

            int id = Convert.ToInt32(grille.CurrentRow.Cells["Dossier"].Value);

            using var cx = Database.CreerConnexion();
            using var cmd = cx.CreateCommand();
            cmd.CommandText = "DELETE FROM reparation WHERE id = @id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();

            Charger();
        }


        static long TrouverOuCreerClient(SqliteConnection cx, SqliteTransaction tr, string nom, string prenom)
        {
            using var cmd = cx.CreateCommand();
            cmd.Transaction = tr;
            cmd.CommandText = @"SELECT id FROM client
                        WHERE nom = @nom COLLATE NOCASE
                          AND prenom = @prenom COLLATE NOCASE
                        LIMIT 1";
            cmd.Parameters.AddWithValue("@nom", nom);
            cmd.Parameters.AddWithValue("@prenom", prenom);

            object? resultat = cmd.ExecuteScalar();
            if (resultat != null)
                return (long)resultat;

            return Inserer(cx, tr,
                "INSERT INTO client (nom, prenom) VALUES (@nom, @prenom); SELECT last_insert_rowid();",
                ("@nom", nom), ("@prenom", prenom));
        }
    }
}

