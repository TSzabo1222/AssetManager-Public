import { Component, ElementRef, ViewChild, AfterViewChecked } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatIconModule } from '@angular/material/icon';
import { AiSearchService } from '../../services/ai-search.service';
import { AiChatMessage } from '../../services/asset.model';

@Component({
  selector: 'app-ai-chat-panel',
  standalone: true,
  imports: [CommonModule, FormsModule, MatIconModule],
  templateUrl: './ai-chat-panel.component.html',
  styleUrl: './ai-chat-panel.component.scss'
})
export class AiChatPanelComponent implements AfterViewChecked {
  @ViewChild('messageList') private messageList?: ElementRef<HTMLDivElement>;

  isOpen = false;
  isLoading = false;
  draft = '';
  messages: AiChatMessage[] = [
    { role: 'assistant', content: 'Hi! Ask me anything about your assets, employees or inventory.' }
  ];

  private shouldScroll = false;

  constructor(private aiSearchService: AiSearchService) {}

  ngAfterViewChecked(): void {
    if (this.shouldScroll && this.messageList) {
      this.messageList.nativeElement.scrollTop = this.messageList.nativeElement.scrollHeight;
      this.shouldScroll = false;
    }
  }

  toggle(): void {
    this.isOpen = !this.isOpen;
    if (this.isOpen) this.shouldScroll = true;
  }

  send(): void {
    const text = this.draft.trim();
    if (!text || this.isLoading) return;

    const history = this.messages.slice();
    this.messages.push({ role: 'user', content: text });
    this.draft = '';
    this.isLoading = true;
    this.shouldScroll = true;

    this.aiSearchService.ask(text, history).subscribe({
      next: (res) => {
        this.messages.push({ role: 'assistant', content: res.reply });
        this.isLoading = false;
        this.shouldScroll = true;
      },
      error: () => {
        this.messages.push({
          role: 'assistant',
          content: "Sorry, I couldn't reach the AI service. Please try again in a moment."
        });
        this.isLoading = false;
        this.shouldScroll = true;
      }
    });
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.send();
    }
  }
}
