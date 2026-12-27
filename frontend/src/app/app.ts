import { DatePipe, DecimalPipe, PercentPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, EMPTY, exhaustMap, timer } from 'rxjs';
import { Dashboard, DashboardService } from './dashboard.service';

@Component({
  selector: 'app-root',
  imports: [DatePipe, DecimalPipe, PercentPipe],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly service = inject(DashboardService);

  protected readonly dashboard = signal<Dashboard | null>(null);
  protected readonly message = signal('Loading...');

  constructor() {
    timer(0, 2000)
      .pipe(
        exhaustMap(() =>
          this.service.get().pipe(
            catchError((error: HttpErrorResponse) => {
              this.message.set(
                error.status === 404
                  ? 'No production data yet. Start the simulator.'
                  : 'Cannot reach the API. Retrying...',
              );
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((data) => {
        this.dashboard.set(data);
        this.message.set('');
      });
  }

  protected percent(value: number, total: number): number {
    return Math.round((value / total) * 100);
  }

  protected label(name: string): string {
    // "QualityControl" -> "Quality control"
    const words = name.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
    return words.charAt(0).toUpperCase() + words.slice(1);
  }
}
