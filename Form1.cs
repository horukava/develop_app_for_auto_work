using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace NIR
{
    public partial class Form1 : Form
    {
        private readonly string connectionString = "Server=127.0.0.1;Port=3306;Database=matf;Uid=root;Pwd=student123;Charset=utf8mb4;";
        private bool _isLoadingGroups;

        // Поля поиска: ключ = имя критерия, значение = TextBox
        private readonly Dictionary<string, TextBox> _searchBoxes = new Dictionary<string, TextBox>();

        public Form1()
        {
            InitializeComponent();

            var buttonDoc = new Button
            {
                Text = "Документ…",
                Location = new Point(456, 8),
                Size = new Size(110, 24)
            };
            buttonDoc.Click += buttonDoc_Click;
            Controls.Add(buttonDoc);
        }

        //  Панель поиска по каждому критерию 

        private void BuildSearchPanel()
        {
            var box = new GroupBox
            {
                Text = "Поиск по полям (частичное совпадение)",
                Location = new Point(12, 48),
                Size = new Size(625, 104)
            };

            AddSearchBox(box, "numberst", "№ (numberst)", 8, 18, 195);
            AddSearchBox(box, "namest", "ФИО (namest)", 211, 18, 195);
            AddSearchBox(box, "base", "base", 414, 18, 195);

            AddSearchBox(box, "groupst", "groupst", 8, 46, 195);
            AddSearchBox(box, "teacherid", "teacher_id", 211, 46, 195);
            AddSearchBox(box, "teachername", "teachername", 414, 46, 195);

            AddSearchBox(box, "theme", "theme", 8, 74, 400);

            var findButton = new Button { Text = "Найти", Location = new Point(414, 73), Size = new Size(95, 24) };
            findButton.Click += (s, e) => LoadStudents(comboBox1.Text);

            var resetButton = new Button { Text = "Сброс", Location = new Point(517, 73), Size = new Size(95, 24) };
            resetButton.Click += (s, e) =>
            {
                foreach (TextBox tb in _searchBoxes.Values) tb.Clear();
                LoadStudents(comboBox1.Text);
            };

            box.Controls.Add(findButton);
            box.Controls.Add(resetButton);
            Controls.Add(box);
            box.BringToFront();

            // Сдвигаем таблицу вниз под панель поиска
            dataGridView1.Location = new Point(12, 156);
            dataGridView1.Size = new Size(625, 362);
        }

        private void buttonDoc_Click(object sender, EventArgs e)
        {
            using (var form = new DocumentForm())
            {
                form.ShowDialog(this);
            }
        }

        private void AddSearchBox(GroupBox parent, string key, string placeholder, int x, int y, int width)
        {
            var tb = new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(width, 23),
                PlaceholderText = placeholder
            };
            tb.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    LoadStudents(comboBox1.Text);
                }
            };
            _searchBoxes[key] = tb;
            parent.Controls.Add(tb);
        }

        //Загрузка данных

        private void Form1_Load(object sender, EventArgs e)
        {
            RefreshData();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            RefreshData();
        }

        private void RefreshData()
        {
            try
            {
                LoadGroups();
                LoadStudents(comboBox1.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка подключения к БД: " + ex.Message);
            }
        }

        private void LoadGroups()
        {
            string currentValue = comboBox1.Text;
            _isLoadingGroups = true;

            using (MySqlConnection connection = new MySqlConnection(connectionString))
            using (MySqlDataAdapter adapter = new MySqlDataAdapter("SELECT `group` FROM `groups` ORDER BY `group`", connection))
            {
                DataTable table = new DataTable();
                adapter.Fill(table);

                comboBox1.Items.Clear();
                comboBox1.Items.Add("Все");
                foreach (DataRow row in table.Rows)
                {
                    comboBox1.Items.Add(row["group"].ToString());
                }
            }

            if (!string.IsNullOrWhiteSpace(currentValue) && comboBox1.Items.Contains(currentValue))
            {
                comboBox1.SelectedItem = currentValue;
            }
            else if (comboBox1.Items.Count > 0)
            {
                comboBox1.SelectedIndex = 0;
            }

            _isLoadingGroups = false;
        }

        private void LoadStudents(string groupFilter = null)
        {
            var conditions = new List<string>();
            var parameters = new List<MySqlParameter>();

            // Быстрый фильтр по группе из comboBox (точное совпадение)
            if (!string.IsNullOrWhiteSpace(groupFilter) && groupFilter != "Все")
            {
                conditions.Add("students.group_st = @groupFilter");
                parameters.Add(new MySqlParameter("@groupFilter", groupFilter));
            }

            // Поиск по каждому критерию (LIKE, частичное совпадение)
            AddSearchCondition(conditions, parameters, "numberst", "CAST(students.number_st AS CHAR)");
            AddSearchCondition(conditions, parameters, "namest", "students.name_st");
            AddSearchCondition(conditions, parameters, "base", "students.base");
            AddSearchCondition(conditions, parameters, "groupst", "students.group_st");
            AddSearchCondition(conditions, parameters, "teacherid", "CAST(students.teacher_id AS CHAR)");
            AddSearchCondition(conditions, parameters, "teachername", "workers.name_worker");
            AddSearchCondition(conditions, parameters, "theme", "students.theme");

            string where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";

            string sql = $@"
SELECT
    students.number_st AS numberst,
    students.name_st AS namest,
    students.base,
    students.group_st AS groupst,
    students.teacher_id AS teacherid,
    workers.name_worker AS teachername,
    students.theme
FROM students
LEFT JOIN workers ON workers.id_worker = students.teacher_id
{where}
ORDER BY students.number_st";

            using (MySqlConnection connection = new MySqlConnection(connectionString))
            using (MySqlCommand command = new MySqlCommand(sql, connection))
            using (MySqlDataAdapter adapter = new MySqlDataAdapter(command))
            {
                command.Parameters.AddRange(parameters.ToArray());
                DataTable table = new DataTable();
                adapter.Fill(table);
                dataGridView1.DataSource = table;
            }
        }

        private void AddSearchCondition(List<string> conditions, List<MySqlParameter> parameters, string key, string column)
        {
            if (_searchBoxes.TryGetValue(key, out TextBox tb) && !string.IsNullOrWhiteSpace(tb.Text))
            {
                string paramName = "@s_" + key;
                conditions.Add($"{column} LIKE {paramName}");
                parameters.Add(new MySqlParameter(paramName, "%" + tb.Text.Trim() + "%"));
            }
        }

        //Остальная логика CRUD

        private bool TryGetCellString(DataGridViewRow row, out string value, params string[] columnNames)
        {
            value = string.Empty;
            if (row == null) return false;

            foreach (string columnName in columnNames)
            {
                if (dataGridView1.Columns.Contains(columnName))
                {
                    object cellValue = row.Cells[columnName].Value;
                    if (cellValue != null && cellValue != DBNull.Value)
                    {
                        value = Convert.ToString(cellValue) ?? string.Empty;
                        return true;
                    }
                }
            }

            if (row.Cells.Count > 0 && row.Cells[0].Value != null && row.Cells[0].Value != DBNull.Value)
            {
                value = Convert.ToString(row.Cells[0].Value) ?? string.Empty;
                return true;
            }

            return false;
        }

        private bool TryGetCurrentStudentId(out long studentId)
        {
            studentId = 0;
            try
            {
                if (textBoxId != null && !string.IsNullOrWhiteSpace(textBoxId.Text) && long.TryParse(textBoxId.Text, out studentId))
                    return true;

                if (dataGridView1?.CurrentRow == null) return false;

                if (!TryGetCellString(dataGridView1.CurrentRow, out string rawId, "numberst", "number_st"))
                    return false;

                return long.TryParse(rawId, out studentId);
            }
            catch
            {
                return false;
            }
        }

        private bool ValidateEditor()
        {
            if (textBoxFullName == null || textBoxBase == null || textBoxGroup == null || textBoxTeacherId == null || textBoxTheme == null)
            {
                MessageBox.Show("Один из элементов формы не инициализирован.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(textBoxFullName.Text) ||
                string.IsNullOrWhiteSpace(textBoxBase.Text) ||
                string.IsNullOrWhiteSpace(textBoxGroup.Text) ||
                string.IsNullOrWhiteSpace(textBoxTeacherId.Text) ||
                string.IsNullOrWhiteSpace(textBoxTheme.Text))
            {
                MessageBox.Show("Заполни поля name_st, base, group_st, teacher_id и theme.");
                return false;
            }

            if (!int.TryParse(textBoxTeacherId.Text, out _))
            {
                MessageBox.Show("teacher_id должен быть числом.");
                return false;
            }

            return true;
        }

        private void buttonAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateEditor()) return;

            try
            {
                long newId;
                using (MySqlConnection connection = new MySqlConnection(connectionString))
                using (MySqlCommand command = new MySqlCommand(@"
INSERT INTO students (name_st, base, group_st, teacher_id, theme)
VALUES (@namest, @base, @groupst, @teacherid, @theme)", connection))
                {
                    command.Parameters.AddWithValue("@namest", textBoxFullName.Text.Trim());
                    command.Parameters.AddWithValue("@base", textBoxBase.Text.Trim());
                    command.Parameters.AddWithValue("@groupst", textBoxGroup.Text.Trim());
                    command.Parameters.AddWithValue("@teacherid", Convert.ToInt32(textBoxTeacherId.Text));
                    command.Parameters.AddWithValue("@theme", textBoxTheme.Text.Trim());

                    connection.Open();
                    command.ExecuteNonQuery();
                    newId = command.LastInsertedId;
                }

                RefreshData();
                SelectStudent(newId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка добавления: " + ex.Message);
            }
        }

        private void buttonUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                if (!TryGetCurrentStudentId(out long studentId))
                {
                    MessageBox.Show("Не удалось определить number_st. Сначала выбери строку в таблице.");
                    return;
                }

                if (!ValidateEditor()) return;

                using (MySqlConnection connection = new MySqlConnection(connectionString))
                using (MySqlCommand command = new MySqlCommand(@"
UPDATE students
SET name_st = @namest,
    base = @base,
    group_st = @groupst,
    teacher_id = @teacherid,
    theme = @theme
WHERE number_st = @numberst", connection))
                {
                    command.Parameters.AddWithValue("@numberst", studentId);
                    command.Parameters.AddWithValue("@namest", textBoxFullName.Text.Trim());
                    command.Parameters.AddWithValue("@base", textBoxBase.Text.Trim());
                    command.Parameters.AddWithValue("@groupst", textBoxGroup.Text.Trim());
                    command.Parameters.AddWithValue("@teacherid", Convert.ToInt32(textBoxTeacherId.Text));
                    command.Parameters.AddWithValue("@theme", textBoxTheme.Text.Trim());

                    connection.Open();
                    command.ExecuteNonQuery();
                }

                RefreshData();
                SelectStudent(studentId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка изменения: " + ex.Message);
            }
        }

        private void buttonDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (!TryGetCurrentStudentId(out long studentId))
                {
                    MessageBox.Show("Сначала выбери запись в таблице.");
                    return;
                }

                if (MessageBox.Show("Удалить выбранную запись?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                using (MySqlConnection connection = new MySqlConnection(connectionString))
                using (MySqlCommand command = new MySqlCommand("DELETE FROM students WHERE number_st = @numberst", connection))
                {
                    command.Parameters.AddWithValue("@numberst", studentId);
                    connection.Open();
                    command.ExecuteNonQuery();
                }

                RefreshData();
                ClearEditors();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления: " + ex.Message);
            }
        }

        private bool TryGetRowId(DataGridViewRow row, out long studentId)
        {
            studentId = 0;
            if (!TryGetCellString(row, out string rawId, "numberst", "number_st"))
                return false;
            return long.TryParse(rawId, out studentId);
        }

        private void SelectStudent(long studentId)
        {
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (TryGetRowId(row, out long currentId) && currentId == studentId)
                {
                    row.Selected = true;
                    dataGridView1.CurrentCell = row.Cells[0];
                    break;
                }
            }
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (!TryGetRowId(dataGridView1.CurrentRow, out _)) return;

            textBoxId.Text = Convert.ToString(dataGridView1.CurrentRow.Cells[0].Value);
            textBoxFullName.Text = TryGetCellString(dataGridView1.CurrentRow, out string fullName, "namest", "name_st") ? fullName : string.Empty;
            textBoxBase.Text = TryGetCellString(dataGridView1.CurrentRow, out string baseValue, "base") ? baseValue : string.Empty;
            textBoxGroup.Text = TryGetCellString(dataGridView1.CurrentRow, out string groupValue, "groupst", "group_st") ? groupValue : string.Empty;
            textBoxTeacherId.Text = TryGetCellString(dataGridView1.CurrentRow, out string teacherId, "teacherid", "teacher_id") ? teacherId : string.Empty;
            textBoxTheme.Text = TryGetCellString(dataGridView1.CurrentRow, out string theme, "theme") ? theme : string.Empty;
        }

        private void ClearEditors()
        {
            textBoxId.Clear();
            textBoxFullName.Clear();
            textBoxBase.Clear();
            textBoxGroup.Clear();
            textBoxTeacherId.Clear();
            textBoxTheme.Clear();
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isLoadingGroups) return;

            try
            {
                LoadStudents(comboBox1.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка фильтрации: " + ex.Message);
            }
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }
    }
}