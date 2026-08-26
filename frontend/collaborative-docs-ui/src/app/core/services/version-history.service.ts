import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { DocumentDto, DocumentVersionDto } from '../models/models';

@Injectable({
  providedIn: 'root'
})
export class VersionHistoryService {
  private readonly baseUrl = 'http://localhost:5000/api/documents';

  constructor(private http: HttpClient) {}

  public getVersions(documentId: string): Observable<DocumentVersionDto[]> {
    return this.http.get<DocumentVersionDto[]>(`${this.baseUrl}/${documentId}/versions`);
  }

  public createSnapshot(documentId: string): Observable<DocumentVersionDto> {
    return this.http.post<DocumentVersionDto>(`${this.baseUrl}/${documentId}/versions/snapshot`, {});
  }

  public restoreVersion(documentId: string, versionNumber: number): Observable<DocumentDto> {
    return this.http.post<DocumentDto>(`${this.baseUrl}/${documentId}/versions/${versionNumber}/restore`, {});
  }
}
