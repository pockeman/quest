using Godot;
using System;
using System.Threading.Tasks;
using System.Collections.Generic;

public partial class Loading : Node2D {
	private const string source_url_root = "https://raw.githubusercontent.com/pockeman/quest/main/";
	private const string source_list = "list.txt";
	private const string source_temp_file = "temp.$$$";
	private const string local_path = "user://";
	FileAccess file=null;
	bool loaded=false;
	
	Label filecount;
	Label filename;
	
	public async override void _Ready() {
		filecount = GetNode<Label>("Control/Label2");
		filename = GetNode<Label>("Control/Label3");
		
		//загружаем список файлов
		filename.Text = source_list;
		bool flag=await DownloadFile(source_url_root+source_list,local_path+source_list);
		if (!flag) {
			GD.Print("Неудалось скачать source_list");
			return;
		}
		FileAccess file = FileAccess.Open(local_path+source_list, FileAccess.ModeFlags.Read);
		if (file==null) {
			GD.Print("Ошибка чтение файла "+local_path+source_list);
			return;
		}
		//читаем список в filelist
		List<string> filelist = new();
		while(!file.EofReached()) {
			string line=file.GetLine();
			line = line.StripEdges();
			line = line.Trim();
			if (line=="") continue;
			if (line[0]==';') continue;
			filelist.Add(line);
		}
		file.Close();
		//загрузка:
		int n=filelist.Count;
		for (int i=0;i<n;i++) {
			filename.Text = filelist[i];
			string path=local_path+filelist[i];
			if (FileAccess.FileExists(path)) continue;
			DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(path.GetBaseDir()));
			bool flag2=await DownloadFile(source_url_root+filelist[i],path);
			if (!flag2) {
				GD.Print("неудалось загрузить файл "+filelist[i]);
				return;
			}
			int p=(int)((i+1)*100.0f/n);
			filecount.Text = p+"/100";
		}
		filecount.Text = 100+"/100";
		filename.Text = "";
		loaded=true;
		
		Image image = Image.LoadFromFile(local_path+filelist[0]);
		ImageTexture texture = ImageTexture.CreateFromImage(image);
		TextureRect picture = new TextureRect();
		picture.Texture = texture;
		picture.Position = new Vector2(0, 0);
		picture.Size = new Vector2(500, 500);
		picture.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		picture.StretchMode = TextureRect.StretchModeEnum.KeepAspect;
		
		AddChild(picture);
	}

	public override void _Process(double delta) {


	}
	
	
	private async Task<bool> DownloadFile(string url, string path) {
		HttpRequest request = new HttpRequest();
		AddChild(request);
		Error error = request.Request(url);
		if (error != Error.Ok) {
			GD.PrintErr("Ошибка запроса: ", error);
			request.QueueFree();
			return false;
		}
		var result = await ToSignal(request, HttpRequest.SignalName.RequestCompleted);
		long responseCode = (long)result[1];
		byte[] data = (byte[])result[3];
		request.QueueFree();
		if (responseCode != 200) {
			GD.PrintErr("Ошибка загрузки: ", responseCode);
			return false;
		}
		string directory = path.GetBaseDir();
		if (!DirAccess.DirExistsAbsolute(directory)) DirAccess.MakeDirRecursiveAbsolute(directory);
		using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
		if (file == null) {
			GD.PrintErr("Не удалось создать файл: ", path);
			return false;
		}
		file.StoreBuffer(data);
		return true;
	}
	
}
