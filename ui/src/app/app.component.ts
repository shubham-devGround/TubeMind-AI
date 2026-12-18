import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { HttpErrorResponse } from '@angular/common/http';
import { VideoApiService } from './services/video-api.service';
import { SourceMatch } from './models/video.models';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent {
  private readonly api = inject(VideoApiService);
  private readonly sanitizer = inject(DomSanitizer);

  videoUrl = '';
  question = '';
  private videoId = '';

  readonly busy = signal(false);
  readonly indexed = signal(false);
  readonly status = signal('');
  readonly answer = signal('');
  readonly sources = signal<SourceMatch[]>([]);
  readonly playerUrl = signal<SafeResourceUrl | null>(null);

  indexVideo(): void {
    if (!this.isYouTubeUrl(this.videoUrl)) {
      this.status.set('Enter a valid YouTube video URL.');
      return;
    }

    this.busy.set(true);
    this.status.set('Fetching captions through RapidAPI and generating embeddings...');
    this.api.indexVideo(this.videoUrl).subscribe({
      next: result => {
        this.setIndexedVideo(result.videoId);
        this.status.set(`Success! ${result.chunkCount} chunks indexed.`);
        this.busy.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.status.set(this.getErrorMessage(error));
        this.busy.set(false);
      }
    });
  }

  askQuestion(): void {
    if (!this.indexed() || !this.question.trim() || this.busy()) return;
    this.busy.set(true);
    this.api.askQuestion(this.videoId, this.question).subscribe({
      next: result => {
        this.answer.set(result.answer);
        this.sources.set(result.sources);
        this.busy.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.answer.set(this.getErrorMessage(error));
        this.busy.set(false);
      }
    });
  }

  timestampUrl(seconds: number): string {
    return `https://www.youtube.com/watch?v=${encodeURIComponent(this.videoId)}&t=${Math.floor(seconds)}s`;
  }

  formatTime(seconds: number): string {
    const value = Math.floor(seconds);
    const hours = Math.floor(value / 3600);
    const minutes = Math.floor((value % 3600) / 60);
    const secs = String(value % 60).padStart(2, '0');
    return hours ? `${hours}:${String(minutes).padStart(2, '0')}:${secs}` : `${minutes}:${secs}`;
  }

  private setIndexedVideo(videoId: string): void {
    this.videoId = videoId;
    this.indexed.set(true);
    this.answer.set('');
    this.sources.set([]);
    // The URL is constructed from the backend-validated 11-character video ID.
    this.playerUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(
      `https://www.youtube.com/embed/${videoId}`));
  }

  private isYouTubeUrl(input: string): boolean {
    try {
      const url = new URL(input);
      return ['youtube.com', 'www.youtube.com', 'm.youtube.com', 'youtu.be'].includes(url.hostname)
        && ['http:', 'https:'].includes(url.protocol);
    } catch { return false; }
  }

  private getErrorMessage(error: HttpErrorResponse): string {
    return typeof error.error?.error === 'string'
      ? error.error.error
      : `Request failed (${error.status || 'network error'}). Check the API configuration.`;
  }
}
