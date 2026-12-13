import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { AiAskRequest, AiAskResponse, AiChatMessage } from './asset.model';

const API_URL = `${environment.apiUrl}/Ai`;

@Injectable({ providedIn: 'root' })
export class AiSearchService {
  constructor(private http: HttpClient) {}

  ask(message: string, history: AiChatMessage[]): Observable<AiAskResponse> {
    const request: AiAskRequest = { message, history };
    return this.http.post<AiAskResponse>(`${API_URL}/ask`, request);
  }
}
