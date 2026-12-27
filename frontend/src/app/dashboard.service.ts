import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface Station {
  name: string;
  completed: number;
  waiting: number;
  isBottleneck: boolean;
}

export interface RecentScan {
  scannedAt: string;
  station: string;
  bundleCode: string;
  quantity: number;
}

export interface Dashboard {
  orderNo: string;
  productName: string;
  status: string;
  quantity: number;
  finished: number;
  stations: Station[];
  recentScans: RecentScan[];
}

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly http = inject(HttpClient);

  get(): Observable<Dashboard> {
    return this.http.get<Dashboard>('http://localhost:5035/api/dashboard');
  }
}
