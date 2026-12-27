import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { App } from './app';
import { Dashboard, DashboardService } from './dashboard.service';

const data: Dashboard = {
  orderNo: 'WO-001',
  productName: 'Navy Suit Jacket',
  status: 'InProgress',
  quantity: 120,
  finished: 20,
  stations: [
    { name: 'Sewing', completed: 40, waiting: 60, isBottleneck: true, isStopped: false },
    { name: 'QualityControl', completed: 40, waiting: 0, isBottleneck: false, isStopped: true },
  ],
  quality: { checked: 40, defective: 2, defects: [{ type: 'Stitching', quantity: 2 }] },
  oee: {
    station: 'Sewing',
    value: 0.684,
    availability: 0.8,
    performance: 0.9,
    quality: 0.95,
    downtimes: [{ reason: 'NeedleBreak', stops: 1, seconds: 5.2 }],
  },
  recentScans: [],
};

describe('App', () => {
  it('should show the line status, OEE and defect rate', () => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [{ provide: DashboardService, useValue: { get: () => of(data) } }],
    });

    const fixture = TestBed.createComponent(App);
    vi.advanceTimersByTime(1);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Navy Suit Jacket');
    expect(text).toContain('Bottleneck');
    expect(text).toContain('Stopped');
    expect(text).toContain('68.4%');
    expect(text).toContain('Needle break');
    expect(text).toContain('5.0%');
    fixture.destroy();
    vi.useRealTimers();
  });
});
