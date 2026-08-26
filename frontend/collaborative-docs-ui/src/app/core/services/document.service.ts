import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { DocumentDto, DocumentSummaryDto, CollaboratorDto, PagedResult } from '../models/models';

@Injectable({
  providedIn: 'root'
})
export class DocumentService {
  private readonly apiUrl = 'http://localhost:5000/api/documents';

  constructor(private http: HttpClient) {}

  public getUserDocuments(page: number = 1, pageSize: number = 20): Observable<PagedResult<DocumentSummaryDto>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    return this.http.get<PagedResult<DocumentSummaryDto>>(this.apiUrl, { params });
  }

  public getDocument(id: string): Observable<DocumentDto> {
    return this.http.get<DocumentDto>(`${this.apiUrl}/${id}`);
  }

  public createDocument(title: string, initialContent?: string): Observable<DocumentDto> {
    return this.http.post<DocumentDto>(this.apiUrl, { title, initialContent });
  }

  public renameDocument(id: string, title: string, rowVersionBase64: string): Observable<DocumentDto> {
    return this.http.put<DocumentDto>(`${this.apiUrl}/${id}/rename`, { title, rowVersionBase64 });
  }

  public saveDocument(id: string, markdownText: string, rowVersionBase64: string): Observable<DocumentDto> {
    return this.http.put<DocumentDto>(`${this.apiUrl}/${id}/save`, { markdownText, rowVersionBase64 });
  }

  public deleteDocument(id: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }

  public shareDocument(id: string, userEmail: string, permission: number): Observable<DocumentDto> {
    return this.http.post<DocumentDto>(`${this.apiUrl}/${id}/share`, { userEmail, permission });
  }

  public removeCollaborator(id: string, userId: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}/collaborators/${userId}`);
  }

  public getCollaborators(id: string): Observable<CollaboratorDto[]> {
    return this.http.get<CollaboratorDto[]>(`${this.apiUrl}/${id}/collaborators`);
  }
}
