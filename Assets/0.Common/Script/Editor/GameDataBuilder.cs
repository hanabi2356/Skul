#if UNITY_EDITOR
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;


#region 데이터 모델

/// <summary>
/// Apps Script 웹앱이 반환하는 탭 목록 JSON의 최상위 구조
/// </summary>
[Serializable]
public class SheetListDTO
{
	public List<SheetInfoDTO> sheets = new List<SheetInfoDTO>();
}

/// <summary>
/// 탭 하나의 이름과 gid
/// </summary>
[Serializable]
public class SheetInfoDTO
{
	public string name;
	public long gid;
}

/// <summary>
/// 시트 헤더에 쓸 수 있는 컬럼 타입
/// </summary>
public enum ColumnType
{
	Int,
	Float,
	String
}

/// <summary>
/// 헤더 한 칸("이름:타입")을 해석한 결과
/// </summary>
public class ColumnSchema
{
	public string Name;
	public ColumnType Type;
}

/// <summary>
/// 검증을 통솨해 DB에 저장할 준비가 된 탭 하나 (테이블 이름 = 앱 이름)
/// </summary>
public class TableData
{
	public string Name;
	public List<ColumnSchema> Columns = new List<ColumnSchema>();
	public List<object[]> Rows = new List<object[]>();
}

#endregion

#region 에디터 창

public class GameDataBuilder : EditorWindow
{
	private const string PrefsKeyWebappUrl = "GameDataBuilder.WebAppUrl";
	private const string PrefsKeySheetId = "GameDataBuilder.SheetId";
	private const string DefaultSheetId = "1zoj2jPcNy26ApGYGjolbxgeDdzjn2NKs8lL_G9oA8cs";
	private const string ExcludeTapPrefix = "_";
	private const string DbFileName = "GameData.db";
	private const int MaxErrorsInDialog = 10;

	private string _webAppUrl;
	private string _sheetId;

	private static string DbPath => Path.Combine(Application.streamingAssetsPath, DbFileName);

	[MenuItem("Tools/Build GameData")]
	public static void ShowWindow()
	{
		GetWindow<GameDataBuilder>("GameData Builder");
	}

	/// <summary>
	/// 창이 열릴 때 EditorPrefs에 저장해 둔 웹앱 URL과 시트 ID를 불러온다
	/// </summary>
	private void OnEnable()
	{
		_webAppUrl = EditorPrefs.GetString(PrefsKeyWebappUrl, string.Empty);
		_sheetId = EditorPrefs.GetString(PrefsKeySheetId, DefaultSheetId);
	}

	/// <summary>
	/// 설정 입력칸과 Build 버튼을 그린다. 입력이 바뀌면 바로 EditorPrefs에 저장
	/// </summary>
	private void OnGUI()
	{
		EditorGUILayout.LabelField("Google Sheet -> SQLite", EditorStyles.boldLabel);

		EditorGUI.BeginChangeCheck();
		_webAppUrl = EditorGUILayout.TextField("Wep App URL", _webAppUrl);
		_sheetId = EditorGUILayout.TextField("Spreadsheet ID", _sheetId);
		if(EditorGUI.EndChangeCheck())
		{
			EditorPrefs.SetString(PrefsKeyWebappUrl, _webAppUrl.Trim());
			EditorPrefs.SetString(PrefsKeySheetId, _sheetId.Trim());
		}

		EditorGUILayout.Space();
		EditorGUILayout.LabelField("출력 경로", DbPath);
		EditorGUILayout.HelpBox($"'{ExcludeTapPrefix}'로 시작하는 탭은 제외됩니다", MessageType.Info);

		bool canBuild = string.IsNullOrWhiteSpace(_webAppUrl) == false && string.IsNullOrWhiteSpace(_sheetId) == false;

		using (new EditorGUI.DisabledScope(canBuild == false))
		{
			if(GUILayout.Button("Build GameData", GUILayout.Height(30)))
			{
				Build();
			}
		}


	}

	/// <summary>
	/// 전체 흐름: 탭 목록 수신 -> 탭별 CSV 수신·검증 -> 오류가 없을 때만 DB 저장
	/// 오류는 모든 탭에서 모아서 한 번에 보여주고, 하나라도 있으면 DB를 건드리지 않는다
	/// </summary>
	private void Build()
	{
		List<string> errors = new List<string>();
		List<TableData> tables = new List<TableData>();

		try
		{
			EditorUtility.DisplayProgressBar("GameData Builder", "탭 목록 가져오는 중...", 0.0f);
			List<SheetInfoDTO> sheets = SheetFetcher.FetchSheetList(_webAppUrl.Trim()).Where(s => !s.name.StartsWith(ExcludeTapPrefix)).ToList();

			if (sheets.Count == 0)
			{
				errors.Add("가져올 데이터 맵이 없습니다");
			}

			for(int i=0; i<sheets.Count(); i++)
			{
				SheetInfoDTO sheet = sheets[i];
				EditorUtility.DisplayProgressBar("GameData Builder", $"{sheet.name} 가져오는 중...", (i + 1.0f) / (sheets.Count + 1.0f));

				string csv = SheetFetcher.FetchCsv(_sheetId.Trim(), sheet.gid);
				TableData table = TableParser.Parse(sheet.name, CsvParser.Parse(csv), errors);
				if(table != null)
				{
					tables.Add(table);
				}
			}

			if(errors.Count > 0)
			{
				ReportErrors(errors);
				return;
			}

			EditorUtility.DisplayProgressBar("GameData Builder", "DB 저장 중...", 1.0f);
			IGameDataWriter writer = new SqliteGameDataWriter(DbPath);
			writer.Write(tables);
			
		}
		catch(Exception e)
		{
			Debug.LogException(e);
			EditorUtility.DisplayDialog("GameData 빌드 실패", e.Message, "OK");
			return;
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}

		AssetDatabase.Refresh();

		string summary = string.Join("\n", tables.Select(t => $"{t.Name} : {t.Rows.Count}행"));
		Debug.Log($"[GameDataBuilder] {DbFileName} 갱신 완료\n{summary}");
		EditorUtility.DisplayDialog("GameData 빌드 성공", $"{DbFileName} 갱신 완료\n\n{summary}", "OK");
	}

	private static void ReportErrors(List<string> errors)
	{
		foreach(string error in errors)
		{
			Debug.LogError($"[GameDataBuilder] {error}");
		}
		string shown = string.Join("\n", errors.Take(MaxErrorsInDialog));
		string more = errors.Count > MaxErrorsInDialog ? $"\n...외 {errors.Count - MaxErrorsInDialog}건 (콘솔 확인)" : string.Empty;
		EditorUtility.DisplayDialog("시트 검증 실패 - DB는 변경되지 않았습니다", shown + more, "OK");
	}
}
#endregion

#region 가져오기
/// <summary>
/// 웹앱에서 탭 목록을, 구글 시트에서 탭별 CSV를 받아오는 역할
/// </summary>
public static class SheetFetcher
{
	private static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

	/// <summary>
	/// Apps Script 웹앱을 호출해 탭 이름,gid 목록을 받아온다
	/// </summary>
	/// <param name="webAppUrl">Apps Script URL</param>
	public static List<SheetInfoDTO> FetchSheetList(string webAppUrl)
	{
		string json = Get(webAppUrl);
		SheetListDTO dto = JsonUtility.FromJson<SheetListDTO>(json);
		if(dto==null || dto.sheets == null)
		{
			throw new Exception($"탭 목록 JSON 파싱 실패: {json}");

		}
		return dto.sheets;
	}

	/// <summary>
	/// 시트 ID와 gid로 해당 탭을 CSV 문자열로 받는다
	/// </summary>
	/// <param name="sheetId"></param>
	/// <param name="gid"></param>
	/// <returns></returns>
	public static string FetchCsv(string sheetId, long gid)
	{
		string url = $"https://docs.google.com/spreadsheets/d/{sheetId}/export?format=csv&gid={gid}";
		return Get(url);
	}

	/// <summary>
	/// GET 요청을 동기로 보내 문자열로 돌려준다
	/// 메인 스레드 교착을 피하려고 Task.Run으로 감싸서 기다리고, 앞에 붙은 BOM은 제거한다
	/// </summary>
	/// <param name="url"></param>
	/// <returns></returns>
	public static string Get(string url)
	{
		HttpResponseMessage response=Task.Run(() => Client.GetAsync(url)).GetAwaiter().GetResult();
		if(response.IsSuccessStatusCode==false)
		{
			throw new Exception($"요청 실패 ({(int)response.StatusCode}): {url}");
		}
		string body = Task.Run(()=> response.Content.ReadAsStringAsync()).GetAwaiter().GetResult();
		return body.TrimStart('\uFEFF'); ;
	}
}
#endregion

#region 파싱·검증
/// <summary>
/// RFC 4180 형식의 CSV 문자열을 행/칸 목록으로 나눈다 (따옴표 안의 쉼표·줄바꿈·"" 처리)
/// </summary>
public static class CsvParser
{
	public static List<List<string>> Parse(string text)
	{
		var rows = new List<List<string>>();
		var row = new List<string>();
		var field = new StringBuilder();
		bool inQuotes = false;

		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];

			if (inQuotes)
			{
				if (c == '"')
				{
					bool isEscaoeQuote = i + 1 < text.Length && text[i + 1] == '"';
					if (isEscaoeQuote)
					{
						field.Append('"');
						i++;
					}
					else
					{
						inQuotes = false;
					}
				}
				else
				{
					field.Append(c);
				}
				continue;
			}
			switch (c)
			{
				case '"':
					inQuotes = true;
					break;
				case ',':
					row.Add(field.ToString());
					field.Clear();
					break;
				case '\r':
					break;
				case '\n':
					row.Add(field.ToString());
					field.Clear();
					rows.Add(row);
					row = new List<string>();
					break;
				default:
					field.Append(c);
					break;
			}

		}
		if(field.Length > 0 || row.Count > 0)
		{
			row.Add(field.ToString());
			rows.Add(row);
		}
		return rows;
	}
}

/// <summary>
/// CSV 행 목록을 헤더 규칙("이름:타입", 첫 컬럼 = ID)에 따라 검증하고 타입이 변환된 TableData로 만든다
/// </summary>
public static class TableParser
{
	private static readonly Regex IdentifierRegex = new Regex(@"^[A-Za-z_][A-Za-z0-9_]*$");

	private static readonly Dictionary<string, ColumnType> TypeMap = new Dictionary<string, ColumnType>(StringComparer.OrdinalIgnoreCase)
	{
		{"int", ColumnType.Int},
		{"float", ColumnType.Float},
		{"string", ColumnType.String},
	};
	/// <summary>
	/// 탭 하나를 검증·변환한다. 오류는 errors에 추가하고, 오류가 하나라고 있으면 null을 반환
	/// 완전히 빈 행은 건너뛴다. 행 번호는 시트 기준(헤더 = 1행)으로 표시
	/// </summary>
	/// <param name="tableName"></param>
	/// <param name="rows"></param>
	/// <param name="errors"></param>
	/// <returns></returns>
	public static TableData Parse(string tableName, List<List<string>> rows, List<string> errors)
	{
		int errorCountBefore = errors.Count;

		if(IdentifierRegex.IsMatch(tableName) == false)
		{
			errors.Add($"[{tableName}] 탭 이름은 영문·숫자·_ 만 사용 가능하고 숫자로 시작할 수 없습니다");
			return null;
		}

		if (rows.Count == 0)
		{
			errors.Add($"[{tableName}] 헤더 행이 없습니다");
			return null;
		}

		var table = new TableData { Name = tableName };
		table.Columns = ParseHeader(tableName, rows[0], errors);
		if(errors.Count > errorCountBefore)
		{
			return null;
		}

		HashSet<string> ids = new HashSet<string>();
		for(int r = 1; r < rows.Count; r++)
		{
			List<string> row = rows[r];
			int sheetRow = r + 1;

			if (row.All(string.IsNullOrWhiteSpace))
			{
				continue;
			}

			if(row.Count != table.Columns.Count)
			{
				errors.Add($"[{tableName}] {sheetRow}해이 칸 개수({row.Count})가 헤더 ({table.Columns.Count}와 다릅니다");
				continue;
			}

			var values = new object[table.Columns.Count];
			for(int c = 0; c < table.Columns.Count; c++)
			{
				values[c] =ParseCall(tableName, sheetRow, table.Columns[c], row[c].Trim(), c == 0, errors);
			}

			string id = row[0].Trim();
			if (id.Length > 0 && ids.Add(id) == false)
			{
				errors.Add($"[{tableName}] {sheetRow}행: ID '{id}가 중복됩니다");
			}
			table.Rows.Add(values);
		}
		return errors.Count > errorCountBefore ? null : table;
	}

	/// <summary>
	/// 헤더 행의 각 칸을 "이름:타입"으로 나눠 ColumnSchema 목록을 만든다
	/// </summary>
	/// <param name="tableName"></param>
	/// <param name="header"></param>
	/// <param name="errors"></param>
	/// <returns></returns>
	private static List<ColumnSchema> ParseHeader(string tableName, List<string>header, List<string> errors)
	{
		List<ColumnSchema> columns = new List<ColumnSchema>();
		HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		for(int c = 0; c < header.Count; c++)
		{
			string cell = header[c].Trim();
			string[] parts = cell.Split(':');

			if(parts.Length != 2)
			{
				errors.Add($"[{tableName}] 헤더 {c + 1}번쩨 킨 '{cell}': '이름:타입' 형식이어야 합니다");
				continue;
			}

			string name = parts[0].Trim();
			string typeText = parts[1].Trim();

			if(IdentifierRegex.IsMatch(name)==false)
			{
				errors.Add($"[{tableName}] 헤더 '{cell}': 컬런 이름은 영문·숫자·_ 만 사용할 수 있습니다");
				continue;
			}
			if(TypeMap.TryGetValue(typeText, out ColumnType type) == false)
			{
				errors.Add($"[{tableName}] 헤더 '{cell}': 지원하지 않는 타입 '{typeText}' (int, float, string)");
				continue;
			}
			if (names.Add(name) == false) 
			{
				errors.Add($"[{tableName}] 헤더 '{name}': 컬럼 이름이 중복됩니다");
				continue;
			}
			columns.Add(new ColumnSchema { Name = name, Type = type });
		}
		return columns;
	}

	/// <summary>
	/// 셀 문자열 하나를 컬럼 타입에 맞는 값(int / float / string)으로 바꾼다
	/// ID 칸과 숫자 칸은 비어 있으면 오류이고, string 칸은 빈 문자열을 허용한다. 소수점은 항상 '.' 기준이다
	/// </summary>
	/// <param name="tableName"></param>
	/// <param name="sheetRow"></param>
	/// <param name="column"></param>
	/// <param name="value"></param>
	/// <param name="isKey"></param>
	/// <param name="errors"></param>
	/// <returns></returns>
	private static object ParseCall(string tableName, int sheetRow, ColumnSchema column, string value, bool isKey, List<string> errors)
	{
		string where = $"[{tableName}] {sheetRow}행 '{column.Name}'";

		if(value.Length == 0)
		{
			if(isKey)
			{
				errors.Add($"{where}: ID가 비어 있습니다");
				return null;
			}
			if (column.Type == ColumnType.String) 
			{
				return string.Empty;
			}
			errors.Add($"{where}: 값이 비어 있습니다");
			return null;
		}

		switch (column.Type)
		{ 
			case ColumnType.Int:
				if(int.TryParse(value, System.Globalization.NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
				{
					return intValue;
				}
				errors.Add($"{where}: int로 변환할 수 없는 값 '{value}'");
				return null;
			case ColumnType.Float:
				if (float.TryParse(value, System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out float floatValue))
				{
					return floatValue;
				}
				errors.Add($"{where}: float로 변환할 수 없는 값 '{value}'");
				return null;

			default:
				return value;
		}
	}
}
#endregion

#region 저장
/// <summary>
/// 검증된 태이블 목록을 저장소에 쓰는 역할 (SQLite -> 나중에 MySQL 구현체 추가)
/// </summary>
public interface IGameDataWriter
{
	void Write(IReadOnlyList<TableData> tables);
}

/// <summary>
/// 테이블 목록을 SQLite 파일로 저장한다
/// 임시 파일에 새 DB를 통째로 만든 뒤 성공하면 덮어쓰므로, 실패해도 기존 DB는 그대로 남고 시트에서 삭제된 탭은 DB에서도 사라진다
/// </summary>
public class SqliteGameDataWriter : IGameDataWriter
{
	private readonly string _dbPath;

	/// <summary>
	/// 최종 DB 파일 경로를 받는다
	/// </summary>
	/// <param name="dbPath"></param>
	public SqliteGameDataWriter(string dbPath)
	{
		_dbPath = dbPath;
	}
	/// <summary>
	/// 임시 경로에 트랜잭션으로 모든 테이블을 생성·삽입 하고, 커밋에 성공하면 최종 경로로 복사한다
	/// Pooling=False로 연결이 닫힐 때 파일 핸들도 바로 풀리게 해서 복사·삭제가 막히지 않게한다
	/// </summary>
	/// <param name="tables"></param>
	public void Write(IReadOnlyList<TableData> tables)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(_dbPath));
		string tempPath = Path.Combine(Path.GetTempPath(), "GameData_build.db");

		if(File.Exists(tempPath))
		{
			File.Delete(tempPath);
		}

		try
		{
			using (var connection = new SqliteConnection($"Data Source = {tempPath};Pooling=False"))
			{
				connection.Open();
				using (SqliteTransaction transaction = connection.BeginTransaction())
				{
					foreach (TableData table in tables)
					{
						CreateTable(connection, transaction, table);
						InsertRows(connection, transaction, table);
					}
					transaction.Commit();
				}
			}
			File.Copy(tempPath, _dbPath, true);
		}
		finally
		{
			if(File.Exists(tempPath))
			{
				File.Delete(tempPath);
			}
		}
	}

	/// <summary>
	/// 컬럼 정의로 CREATE TABLE을 실행한다. 첫 번째 컬럼을 PRIMARY KEY로 지정한다
	/// 테이블·컬럼 이름은 TableParser에서 식별자 검증을 마쳤으므로 따움표로만 감싼다
	/// </summary>
	/// <param name="connection"></param>
	/// <param name="transaction"></param>
	/// <param name="table"></param>
	private static void CreateTable(SqliteConnection connection, SqliteTransaction transaction, TableData table)
	{
		string columns = string.Join(", ", table.Columns.Select(c => $"\"{c.Name}\" {ToSqlType(c.Type)}"));
		string primaryKey = table.Columns[0].Name;

		using (SqliteCommand command = connection.CreateCommand())
		{
			command.Transaction = transaction;
			command.CommandText = $"CREATE TABLE \"{table.Name}\"({columns}, PRIMARY KEY(\"{primaryKey}\"));";
			command.ExecuteNonQuery();
		}
	}

	/// <summary>
	/// 파라미터를 한 번 준비해 두고 행마다 값만 바꿔 INSERT를 실행한다
	/// </summary>
	/// <param name="connection"></param>
	/// <param name="transaction"></param>
	/// <param name="table"></param>
	private static void InsertRows(SqliteConnection connection, SqliteTransaction transaction, TableData table)
	{
		string columnsNames = string.Join(", ", table.Columns.Select(c => $"\"{c.Name}\""));
		string[] parameterNames = Enumerable.Range(0, table.Columns.Count).Select(i => $"$p{i}").ToArray();

		using (SqliteCommand command = connection.CreateCommand())
		{
			command.Transaction = transaction;
			command.CommandText = $"INSERT INTO \"{table.Name}\"({columnsNames}) VALUES({string.Join(", ", parameterNames)});";

			SqliteParameter[] parameters=table.Columns.Select((c, i) => command.Parameters.Add(parameterNames[i], ToSqliteType(c.Type))).ToArray();

			foreach (object[] row in table.Rows)
			{
				for(int i=0; i<parameters.Length; i++)
				{
					parameters[i].Value = row[i];
				}
				command.ExecuteNonQuery();
			}
		}
	}

	/// <summary>
	/// 컬럼 타입을 CREATE TABLE에 쓸 SQL 타입 이름으로 바꾼다
	/// </summary>
	/// <param name="type"></param>
	/// <returns></returns>
	private static string ToSqlType(ColumnType type)
	{
		switch (type)
		{
			case ColumnType.Int: return "INTEGER";
			case ColumnType.Float: return "REAL";
			default: return "TEXT";
		}

	}

	/// <summary>
	/// 컬럼 타입을 파라미터 바인딩용 SqliteTyype으로 바꾼다
	/// </summary>
	/// <param name="type"></param>
	/// <returns></returns>
	private static SqliteType ToSqliteType(ColumnType type)
	{
		switch(type)
		{
			case ColumnType.Int: return SqliteType.Integer;
			case ColumnType.Float: return SqliteType.Real;
			default: return SqliteType.Text;	
		}
	}
}
#endregion

#endif
