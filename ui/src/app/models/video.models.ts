export interface IndexVideoResponse {
  videoId: string;
  chunkCount: number;
  message: string;
}

export interface SourceMatch {
  chunkId: number;
  startSeconds: number;
  text: string;
  score: number;
}

export interface AskQuestionResponse {
  answer: string;
  sources: SourceMatch[];
}
