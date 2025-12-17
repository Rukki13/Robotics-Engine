from pymodbus.client import ModbusSerialClient
from pymodbus import FramerType
from pymodbus import ModbusException


class MightyZAPClient:
    OVERLOAD_ERROR = "Overload Error"
    LOW_INPUT_VOLTAGE_ERROR = "Low Input Voltage Error"
    HIGH_INPUT_VOLTAGE_ERROR = "High Input Voltage Error"
    ANY_ERROR = "Any Error"

    def __init__(self, port, baudrate=57600):
        self.client = ModbusSerialClient(port=port, framer=FramerType.RTU, baudrate=baudrate, bytesize=8, parity='N',
                                         stopbits=1, timeout=2, retries=1)
        self.error = False

    def connect(self):
        succ = self.client.connect()
        return succ

    def disconnect(self):
        self.client.close()

    def error_ocurred(self):
        return self.error

    # ## getter

    def get_present_position(self, device_id: int) -> int:
        try:
            r_result = self.client.read_holding_registers(address=210, count=1, device_id=device_id)
            if r_result.isError():
                self.error = True
                return -1
            return r_result.registers[0]
        except ModbusException:
            self.error = True
            return -2

    def get_present_current(self, device_id: int) -> int:
        try:
            r_result = self.client.read_holding_registers(address=211, count=1, device_id=device_id)
            if r_result.isError():
                self.error = True
                return -1
            return r_result.registers[0]
        except ModbusException:
            self.error = True
            return -2

    def get_present_motor_pwm(self, device_id: int) -> int:
        try:
            r_result = self.client.read_holding_registers(address=213, count=1, device_id=device_id)
            if r_result.isError():
                self.error = True
                return -1
            return r_result.registers[0]
        except ModbusException:
            self.error = True
            return -2

    def get_present_voltage(self, device_id: int) -> int:
        try:
            r_result = self.client.read_holding_registers(address=214, count=1, device_id=device_id)
            if r_result.isError():
                self.error = True
                return -1
            return r_result.registers[0]
        except ModbusException:
            self.error = True
            return -2

    def get_hardware_error(self, device_id: int) -> dict:
        result = {}
        try:
            r_result = self.client.read_holding_registers(address=204, count=1, device_id=device_id)
            if r_result.isError():
                self.error = True
                result["Error"] = -1
                return result

            error_int = r_result.registers[0]
            result[self.ANY_ERROR] = error_int > 0
            if result[self.ANY_ERROR]:
                result[self.OVERLOAD_ERROR] = error_int & (1 << 5) == (1 << 5),
                result[self.LOW_INPUT_VOLTAGE_ERROR] = error_int & (1 << 1) == (1 << 1),
                result[self.HIGH_INPUT_VOLTAGE_ERROR] = error_int & (1 << 0) == (1 << 0)
            else:
                result[self.OVERLOAD_ERROR] = False,
                result[self.LOW_INPUT_VOLTAGE_ERROR] = False,
                result[self.HIGH_INPUT_VOLTAGE_ERROR] = False

            return result
        except ModbusException:
            self.error = True
            result["Error"] = -2
            return result

    def get_short_stroke_limit(self, device_id: int) -> int:
        try:
            r_result = self.client.read_holding_registers(address=11, count=1, device_id=device_id)
            if r_result.isError():
                self.error = True
                return -1
            return r_result.registers[0]
        except ModbusException:
            self.error = True
            return -2

    def get_long_stroke_limit(self, device_id: int) -> int:
        try:
            r_result = self.client.read_holding_registers(address=12, count=1, device_id=device_id)
            if r_result.isError():
                self.error = True
                return -1
            return r_result.registers[0]
        except ModbusException:
            self.error = True
            return -2

    def get_start_compliance_margin(self, device_id: int) -> int:
        try:
            r_result = self.client.read_holding_registers(address=13, count=1, device_id=device_id)
            if r_result.isError():
                self.error = True
                return -1
            return r_result.registers[0]
        except ModbusException:
            self.error = True
            return -2

    def get_end_compliance_margin(self, device_id: int) -> int:
        try:
            r_result = self.client.read_holding_registers(address=14, count=1, device_id=device_id)
            if r_result.isError():
                self.error = True
                return -1
            return r_result.registers[0]
        except ModbusException:
            self.error = True
            return -2

    # ## setter

    def set_goal_position(self, goal: int, device_id: int) -> bool:
        try:
            w_result = self.client.write_register(address=205, value=goal, device_id=device_id)
            if w_result.isError():
                self.error = True
                return False
            return True
        except ModbusException:
            self.error = True
            return False

    def set_goal_speed(self, speed: int, device_id: int) -> bool:
        try:
            w_result = self.client.write_register(address=208, value=speed, device_id=device_id)
            if w_result.isError():
                self.error = True
                return False
            return True
        except ModbusException:
            self.error = True
            return False

    def set_goal_current(self, current: int, device_id: int) -> bool:
        try:
            w_result = self.client.write_register(address=209, value=current, device_id=device_id)
            if w_result.isError():
                self.error = True
                return False
            return True
        except ModbusException:
            self.error = True
            return False

    def restart(self, device_id: int) -> bool:
        try:
            w_result = self.client.write_register(address=231, value=1, device_id=device_id)
            if w_result.isError():
                self.error = True
                return False
            return True
        except ModbusException:
            self.error = True
            return False
