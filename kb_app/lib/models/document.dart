class Document {
  final String id;
  final String title;
  final String path;
  String content;

  Document({
    required this.id,
    required this.title,
    required this.path,
    this.content = '',
  });

  factory Document.fromJson(Map<String, dynamic> json) => Document(
    id: json['id'],
    title: json['title'],
    path: json['path'] ?? '',
    content: json['content'] ?? '',
  );

  Map<String, dynamic> toJson() => {
    'title': title,
    'path': path,
    'content': content,
  };
}