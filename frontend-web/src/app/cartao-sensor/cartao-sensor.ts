import { DecimalPipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { Sensor } from '../modelos';

@Component({
  imports: [DecimalPipe],
  selector: 'app-cartao-sensor',
  styleUrl: './cartao-sensor.css',
  templateUrl: './cartao-sensor.html',
})
export class CartaoSensor {
  readonly sensor = input.required<Sensor>();
}
