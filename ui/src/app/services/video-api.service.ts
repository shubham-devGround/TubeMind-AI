import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { AskQuestionResponse, IndexVideoResponse } from '../models/video.models';

@Injectable({ providedIn: 'root' })
export class VideoApiService {
  private readonly http = inject(HttpClient);

  indexVideo(youTubeUrl: string) {
    return this.http.post<IndexVideoResponse>(
      `${environment.apiUrl}/videos/index`, { youTubeUrl });
  }

  askQuestion(videoId: string, question: string) {
    return this.http.post<AskQuestionResponse>(
      `${environment.apiUrl}/chat/ask`, { videoId, question });
  }
}
