import 'package:dio/dio.dart';
import '../models/document.dart';

class ApiService {
  final Dio _dio = Dio()
    ..options.baseUrl = 'http://localhost:5000/api';
  
  Future<List<Document>> getDocuments() async {
    final res = await _dio.get('/documents');
    return (res.data as List).map((j) => Document.fromJson(j)).toList();
  }

  Future<Document> getDocument(String id) async {
    final res = await _dio.get('/documents/$id');
    return Document.fromJson(res.data);
  }
  
  Future<Document> createDocument(String title, String path) async {
    final res = await _dio.post('/documents', data: {
      'title': title,
      'path': path,
      'content': '',
    });
    return Document.fromJson(res.data);
  }

  Future<void> saveDocument(Document doc) async {
    await _dio.put('/documents/${doc.id}', data: doc.toJson());
  }

  Future<void> deleteDocument(String id) async {
    await _dio.delete('/documents/$id');
  }
}