using Data;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ToolBar;

namespace LoginC
{
    public partial class Suppliers : Form
    {
        //Variables Globales
        public int ID;//Variable del ID del usuario que accede al sistema 
        public string name;//Variable del nombre del usuario que accede al sitema
        private string connectionString;//Variable para la cadena de conexion hacia DB

        public Suppliers(int userId, string username)
        {
            InitializeComponent();
            this.Load += Suppliers_Load;

            Connection conexionDB = new Connection();
            connectionString = conexionDB.cadena_conexion();

            // 2. Ahora loadData() puede usar connectionString
            loadData();

            // El evento de carga solo se usará para llenar el ListBox si lo deseas
            this.Load += Suppliers_Load;

            ID = userId; name = username;

            // Configuración básica para simular un TextArea
            txtDescription.Multiline = true;
            txtDescription.ScrollBars = ScrollBars.Vertical; // Añade barra de desplazamiento
            txtDescription.AcceptsReturn = true;            // Permite usar la tecla 'Enter'
            txtDescription.Size = new System.Drawing.Size(400, 200); // Tamaño grande
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // 1. Recopilar y validar los datos de los controles
            string codeSupplier = txtCode.Text.Trim();
            string nameSupplier = txtName.Text.Trim();
            string description = txtDescription.Text.Trim();

            // Validación de campos numéricos (Price y Quantity)
            if (!decimal.TryParse(txtPrice.Text, out decimal price))
            {
                MessageBox.Show("El Precio debe ser un valor numérico válido.", "Error de Validación", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!int.TryParse(txtQuantity.Text, out int quantity))
            {
                MessageBox.Show("La Cantidad debe ser un número entero válido.", "Error de Validación", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!decimal.TryParse(txtPrice.Text, out decimal cantidadBase))
            {
                MessageBox.Show("Por favor, ingrese un valor numérico válido en la cantidad base.", "Error de Entrada", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtPrice.Focus();
                return;
            }

            // 2. Obtener el porcentaje de IVA seleccionado
            if (lblIva.SelectedItem == null)
            {
                MessageBox.Show("Por favor, seleccione un porcentaje de IVA.", "Error de Selección", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // El valor seleccionado es un string (ej: "16"). Intentamos convertirlo a decimal.
            string ivaString = lblIva.SelectedItem.ToString();
            if (!decimal.TryParse(ivaString, out decimal ivaPorcentaje))
            {
                MessageBox.Show("Error al leer el porcentaje de IVA.", "Error Interno", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 3. Convertir el porcentaje a factor decimal (ej: 16 -> 0.16)
            decimal factorIva = ivaPorcentaje / 100m;

            // 4. Calcular el monto del IVA
            decimal montoIva = cantidadBase * factorIva;

            // 5. Calcular el total (Cantidad Base + Monto IVA)
            decimal totalFinal = cantidadBase + montoIva;

            // 2. Establecer valores automáticos (asumiendo lógica básica)
            int status = 1; // Por defecto: Activo
            int createdBy = 1; // ID del usuario actual (debería venir de la sesión)
            int updatedBy = 1;
            DateTime createdAt = DateTime.Now;
            DateTime updatedAt = DateTime.Now;

            DialogResult resultado = MessageBox.Show(
            "Se ha calculado el IVA inicial. ¿Desea aplicar un IVA adicional antes de guardar?",
            "Confirmación de IVA",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question
            );

            // 3. Flujo de Control
            if (resultado == DialogResult.Yes)
            {

                if (resultado == DialogResult.Yes)
                {
                    FormIva formAdicional = new FormIva();

                    // PASAR LOS DATOS BÁSICOS
                    formAdicional.CodeSupplier = codeSupplier;
                    formAdicional.NameSupplier = nameSupplier;
                    formAdicional.Description = description;
                    formAdicional.TotalBase = totalFinal;
                    formAdicional.Quantity = quantity;


                    // **PASAR LA FUNCIÓN DE GUARDADO
                    // La expresión lambda captura las variables del scope (createdBy, createdAt, updatedBy) 
                    // y solo recibe las variables actualizadas (total) y las básicas desde FormIva.
                    // Firmamos el delegado para los parámetros que **FormIva le devolverá/proporcionará** // (code, name, desc, total, qty, status, createdBy, updatedBy)

                    formAdicional.GuardarEnDBDelegate = (code, name, desc, total, qty, stat, cBy, uBy) =>
                    {
                        // La expresión lambda llama a tu función original, añadiendo las fechas
                        // que FormIva no tiene.
                        return GuardarProveedorEnDB(code, name, desc, total, qty, stat, cBy, createdAt, uBy);
                    };

                    formAdicional.ShowDialog();
                }
            }
            else if(resultado == DialogResult.No) 
                {
                // 3. Llamar a la función que ejecuta la inserción SQL
                bool exito = GuardarProveedorEnDB(codeSupplier, nameSupplier, description, totalFinal, quantity, status, createdBy, createdAt, updatedBy);
                MessageBox.Show("Datos guardados exitosamente con IVA inicial.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                StyleDataGridView();
            }
        }
      
        public bool GuardarProveedorEnDB(string code, string name, string desc, decimal totalFinal, int qty,int status, int createdBy, DateTime createdAt, int updatedBy)
        {
            // Consulta SQL con parámetros para evitar la inyección SQL (SIEMPRE usar parámetros)
            string query = @"INSERT INTO Suppliers ( Code_Supplier, Name_Supplier, Description, Price, Quantity,  Status, Created_By, Created_At, Updated_By,Updated_At ) VALUES ( @Code, @Name, @Desc, @Price, @Quantity,  @Status, @CreatedBy, @CreatedAt, @Updated_By, @Updated_At);";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    // Definición de los parámetros
                    command.Parameters.AddWithValue("@Code", code);
                    command.Parameters.AddWithValue("@Name", name);
                    command.Parameters.AddWithValue("@Desc", desc);
                    // Asegúrate de que los tipos coincidan con la DB (DECIMAL(10,2))
                    command.Parameters.AddWithValue("@Price", totalFinal);
                    command.Parameters.AddWithValue("@Quantity", qty);
                    command.Parameters.AddWithValue("@Status", 1);
                    command.Parameters.AddWithValue("@CreatedBy", createdBy);
                    command.Parameters.AddWithValue("@CreatedAt", createdAt);
                    command.Parameters.AddWithValue("@Updated_By", updatedBy);
                    command.Parameters.AddWithValue("@Updated_At", createdAt);
                    try
                    {
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        loadData();
                        return rowsAffected > 0; // Retorna true si se insertó al menos una fila


                    }
                    catch (Exception ex)
                    {
                        // Muestra un mensaje de error si la inserción falla
                        MessageBox.Show($"Error al guardar el proveedor: {ex.Message}", "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }
                }
            }

        }
   
        private void Suppliers_Load(object sender, EventArgs e)
        {
            // 3 Llenar ListBox del numero 1 al 100
            for (int i = 1; i <= 100; i++)
            {
                lblIva.Items.Add(i);
            }
            StyleDataGridView();
        }

        public void StyleDataGridView()
        {
            // 1. Asegurar la selección de filas completas
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            // 2. Opcional: Permitir solo una selección a la vez
            dataGridView1.MultiSelect = false;

            // 3. Opcional: Mostrar los encabezados de fila (los cuadros grises)
            dataGridView1.RowHeadersVisible = true;

            // Estilo por defecto para todas las celdas de datos
            dataGridView1.DefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            dataGridView1.DefaultCellStyle.BackColor = Color.White;
            dataGridView1.DefaultCellStyle.ForeColor = Color.Black;

            // Opcional: Alternar colores de fila para mejor lectura
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor = Color.LightBlue;


            // --- ESTILO DEL ENCABEZADO (HEADER) ---

            // Estilo específico para las celdas del encabezado
            dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Tahoma", 11, FontStyle.Bold);

            // Color de fondo del encabezado
            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(0, 30, 80);

            // Color de la fuente del encabezado
            dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;

            // Opcional: Asegurar que el estilo se aplique visualmente
            dataGridView1.EnableHeadersVisualStyles = false;

            // Opcional: Ajustar la altura del encabezado (en píxeles)
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
            dataGridView1.ColumnHeadersHeight = 30; // 30 píxeles de altura

            // Opcional: Ajustar el tamaño de las columnas automáticamente al contenido o a la vista
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Opcional: Impedir que el usuario modifique los datos directamente
            dataGridView1.ReadOnly = true;

            // Opcional: No permitir añadir nuevas filas vacías al final
            dataGridView1.AllowUserToAddRows = false;
        }
        //Metodo para cargar datos de SQL al DataGridView
        public void loadData()
        {
            //Cadena de conexion SQL
            string query = "SELECT Id_Supplier, Code_Supplier, Name_Supplier, Description, Price, Quantity, Created_At FROM Suppliers"; // Tu consulta SQL

            // Usamos bloques 'using' para asegurar que la conexión y el comando se cierren y se eliminen correctamente.
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // 1. Crear el adaptador de datos
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, connection))
                    {
                        // 2. Crear un DataTable para contener los datos
                        DataTable dataTable = new DataTable();

                        // 3. Llenar el DataTable con los datos del adaptador
                        adapter.Fill(dataTable);

                        //Asignar los datos
                        dataGridView1.DataSource = dataTable;

                        //Cambiar los nombres de los encabezados manualmente
                        dataGridView1.Columns["Id_Supplier"].HeaderText = "ID";
                        dataGridView1.Columns["Code_Supplier"].HeaderText = "Codigo";
                        dataGridView1.Columns["Name_Supplier"].HeaderText = "Proveedor";
                        dataGridView1.Columns["Description"].HeaderText = "Descripccion";
                        dataGridView1.Columns["Price"].HeaderText = "Precio";
                        dataGridView1.Columns["Quantity"].HeaderText = "Cantidad";
                        dataGridView1.Columns["Created_At"].HeaderText = "Fecha Creación";

                        // 4. Asignar el DataTable al DataGridView
                        dataGridView1.DataSource = dataTable;
                    }
                }
            }
            catch (Exception ex)
            {
                // Manejo de errores (puedes mostrar un mensaje de error)
                MessageBox.Show("Error al cargar los datos: " + ex.Message);
            }
        }

        //Metodo que quita el foco de todo el formulario
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            this.ActiveControl = null; // Quita el foco de cualquier control
        }

        private void btnSave_MouseEnter(object sender, EventArgs e)
        {

            btnSave.BackColor = Color.FromArgb(0, 30, 80);
            btnSave.ForeColor = Color.White;
        }

        private void btnSave_MouseLeave(object sender, EventArgs e)
        {
            btnSave.BackColor = Color.FromArgb(0, 82, 138);
            btnSave.ForeColor = Color.White;
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            Dashboard F3 = new Dashboard(ID, name);
            F3.Show();
            this.Hide();
            // Mostrar el siguiente formulario
        }
    }
}
